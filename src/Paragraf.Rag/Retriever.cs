using System.Diagnostics;
using Microsoft.Extensions.AI;
using Paragraf.Core.Law;
using Paragraf.Core.Search;

namespace Paragraf.Rag;

/// <summary>Which parts of the hybrid search run. The eval set compares them (ablations).</summary>
public sealed record RetrievalSettings
{
    public bool Vector { get; init; } = true;
    public bool Lexical { get; init; } = true;
    public bool NamedArticles { get; init; } = true;
    public bool Rewrite { get; init; } = true;
    public int CandidatesPerList { get; init; } = 30;
    /// <summary>Weight of the BM25 list in rank fusion (the vector list weighs 1).</summary>
    public double LexicalWeight { get; init; } = 0.5;
    /// <summary>How many distinct articles go into the prompt.</summary>
    public int Articles { get; init; } = 8;
    /// <summary>Search each separate rule the rewriter lists on its own, and keep the best article of each.</summary>
    public bool Parts { get; init; } = true;
    /// <summary>Bring the provisions that set a rate or an amount an article found defines (VAT art. 146ef for art. 41).</summary>
    public bool Setters { get; init; } = true;

    public string Describe() => string.Join('+', new[]
    {
        Vector ? "vector" : null, Lexical ? $"bm25x{LexicalWeight}" : null, NamedArticles ? "named" : null, Rewrite ? "rewrite" : null,
        Rewrite && Parts ? "parts" : null, Setters ? "setters" : null,
    }.Where(s => s is not null)) + $"/k{Articles}";
}

/// <param name="Key">The article's key across acts: bare (<c>151^1</c>) or with the act's code (<c>pit:30c</c>).</param>
/// <param name="Text">What the model reads: the article as it reads on the date, or, for an article too long to read
/// whole, its parts that best match the question, in the act's order.</param>
public sealed record RetrievedArticle(Article Article, IReadOnlyList<string> MatchedChunks, double Score, string? Key = null, string? Text = null)
{
    public string QualifiedKey => Key ?? Article.Key;

    public string Render(DateOnly date) => Text ?? Article.Render(date);
}

public sealed record Retrieval(
    IReadOnlyList<RetrievedArticle> Articles,
    IReadOnlyList<RankFusion.Ranked> RankedChunks,
    RewrittenQuery? Rewrite,
    TimeSpan Elapsed,
    UsageDetails? RewriteUsage)
{
    /// <summary>
    /// Points of articles not in <see cref="Articles"/> that those articles refer to by number, as
    /// "sus: art. 6 ust. 1 pkt 5: osobami prowadzącymi pozarolniczą działalność …": they say who a reference covers.
    /// </summary>
    public IReadOnlyList<string> ReferencedPoints { get; init; } = [];
}

/// <summary>
/// Hybrid retrieval: nearest chunks by embedding, chunks by lexical terms, and articles the question
/// names, fused by reciprocal rank; then the chunks are grouped into whole articles as they read on
/// the date ("small to big").
/// </summary>
public sealed class Retriever(
    LawLibrary library,
    ChunkStore store,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    QueryRewriter rewriter)
{
    /// <summary>An article longer than this goes to the model as its parts that best match the question, not whole. No
    /// article of the Labour Code is this long; art. 12 of the ryczałt act (the rates) is 16,700 characters and goes
    /// whole; art. 21 of the PIT act (the exemptions) is 118,000.</summary>
    public const int MaxArticleChars = 20_000;

    /// <summary>How much of a long article goes to the model.</summary>
    public const int FragmentChars = 12_000;

    public async Task<Retrieval> RetrieveAsync(string question, DateOnly date, RetrievalSettings settings, CancellationToken ct = default)
    {
        var watch = Stopwatch.StartNew();
        var act = library.CorpusId;
        RewrittenQuery? rewrite = null;
        UsageDetails? rewriteUsage = null;
        if (settings.Rewrite)
        {
            (rewrite, rewriteUsage) = await rewriter.RewriteAsync(question, ct);
        }
        var searchText = rewrite is null ? question : $"{rewrite.PolishQuery}\n{string.Join(' ', rewrite.Keywords)}";

        var lists = new List<(string Name, IReadOnlyList<string> Ids, double Weight)>();
        var vectorTask = settings.Vector
            ? EmbedAndSearch(act, rewrite is null ? question : rewrite.PolishQuery, date, settings.CandidatesPerList, ct)
            : Task.FromResult<(float[]? Query, IReadOnlyList<ChunkStore.Hit> Hits)>((null, []));
        var lexical = settings.Lexical
            ? library.Bm25.Search(searchText, settings.CandidatesPerList, id => library.Chunk(id)!.Validity.IsInForceOn(date)).Select(h => h.Id).ToList()
            : [];
        var (queryVector, vector) = await vectorTask;

        if (settings.Vector) lists.Add(("vector", vector.Select(h => h.Id).ToList(), 1.0));
        if (settings.Lexical) lists.Add(("lexical", lexical, settings.LexicalWeight));
        if (settings.NamedArticles)
        {
            var named = NamedChunks(question, date).Concat(rewrite is null ? [] : RewriteChunks(rewrite.Articles, date)).Distinct().ToList();
            // A named article is what the user asked about: it outranks anything a search can find.
            if (named.Count > 0) lists.Add(("named", named, 3.0));
        }

        // "Base and rate", "relief and the tax it reduces": each rule is searched on its own, and its best article is
        // kept below, so a question about two things does not get eight articles about the first.
        var parts = settings.Parts && rewrite is not null
            ? rewrite.Parts.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().Take(4).ToList()
            : [];
        var partLists = await Task.WhenAll(parts.Select(async (part, i) =>
        {
            var own = new List<(string Name, IReadOnlyList<string> Ids, double Weight)>();
            if (settings.Vector) own.Add(($"part{i + 1}-vector", (await EmbedAndSearch(act, part, date, settings.CandidatesPerList, ct)).Hits.Select(h => h.Id).ToList(), 1.0));
            if (settings.Lexical) own.Add(($"part{i + 1}-lexical", library.Bm25.Search(part, settings.CandidatesPerList, id => library.Chunk(id)!.Validity.IsInForceOn(date)).Select(h => h.Id).ToList(), settings.LexicalWeight));
            return own;
        }));
        foreach (var own in partLists) lists.AddRange(own);

        var fused = RankFusion.Fuse(lists);
        var candidates = new List<(Article Article, string Key, List<string> Matched, double Score)>();
        foreach (var group in fused.GroupBy(r => library.Chunk(r.Id)?.Article))
        {
            if (group.Key is null) continue;
            var article = library.Find(group.Key, date);
            if (article is null || article.Repealed) continue;
            candidates.Add((article, group.Key, group.Select(r => r.Id).ToList(), group.Max(r => r.Score)));
        }
        var kept = partLists
            .Select(own => RankFusion.Fuse(own).Select(r => library.Chunk(r.Id)?.Article).FirstOrDefault(k => candidates.Any(c => c.Key == k)))
            .OfType<string>().Distinct().ToList();
        var top = kept.Select(k => candidates.First(c => c.Key == k))
            .Concat(candidates.OrderByDescending(a => a.Score).Where(c => !kept.Contains(c.Key)))
            .Take(settings.Articles)
            .ToList();

        // A rate an article found defines may be set by another provision: VAT art. 41 says 22 %, the transitional
        // art. 146ef sets 23 % now. Up to two such provisions in force join, ranked next to the article they set.
        if (settings.Setters)
        {
            var setters = top.SelectMany(c => library.SettersOf(c.Key, date).Select(k => (Key: k, c.Score)))
                .Where(s => top.All(c => c.Key != s.Key)).DistinctBy(s => s.Key).Take(2)
                .Select(s => candidates.FirstOrDefault(c => c.Key == s.Key) is { Article: not null } found
                    ? found with { Score = Math.Max(found.Score, s.Score) }
                    : (Article: library.Find(s.Key, date)!, s.Key, Matched: new List<string>(), s.Score))
                .ToList();
            var reserved = kept.Concat(setters.Select(s => s.Key)).ToList();
            top = kept.Select(k => top.First(c => c.Key == k)).Concat(setters)
                .Concat(top.Where(c => !reserved.Contains(c.Key)))
                .Take(settings.Articles)
                .ToList();
        }
        top = top.OrderByDescending(a => a.Score).ToList();

        // A long article is in the top because a few of its chunks matched; which of its parts the model reads is decided
        // by ranking all of its chunks against the question, not only the few that made the lists above.
        var longKeys = top.Where(c => c.Article.Render(date).Length > MaxArticleChars).Select(c => c.Key).ToList();
        var within = longKeys.Count > 0 && queryVector is not null
            ? await store.RankWithinAsync(act, queryVector, longKeys, date, ct)
            : [];
        var articles = top.Select(c => new RetrievedArticle(c.Article, c.Matched, c.Score, c.Key,
            longKeys.Contains(c.Key) ? Fragments(c.Article, c.Key, c.Matched, within, string.Join('\n', parts.Prepend(searchText)), date, settings) : null)).ToList();
        return new Retrieval(articles, fused, rewrite, watch.Elapsed, rewriteUsage)
        {
            ReferencedPoints = library.IsMultiAct ? FindReferencedPoints(articles, date) : [],
        };
    }

    /// <summary>How many referenced points go into the prompt at most.</summary>
    public const int MaxReferencedPoints = 12;

    /// <summary>
    /// The points the given articles refer to by number that the model does not have, in the order they are referred
    /// to. An article given whole has all its points. One given in parts may lack the point: art. 21 ust. 44 of the PIT
    /// act sets one limit for "ust. 1 pkt 148 i 152–154", and pkt 148 (the relief for the young) is not always among
    /// the parts of art. 21 that match the question.
    /// </summary>
    private IReadOnlyList<string> FindReferencedPoints(IReadOnlyList<RetrievedArticle> articles, DateOnly date)
    {
        var given = articles.ToDictionary(a => a.QualifiedKey);
        var points = new List<string>();
        foreach (var item in articles)
        {
            var (code, number) = Act.Split(item.QualifiedKey);
            if (library.ActByCode(code) is not { } act) continue;
            foreach (var reference in PointReferences.Find(item.Render(date), number))
            {
                if (given.TryGetValue(Act.Qualify(code, reference.Article), out var target)
                    && (target.Text is null || target.Text.Split('\n').Any(l => l.StartsWith(reference.Point + ")", StringComparison.Ordinal))))
                {
                    continue;
                }
                if (PointReferences.Resolve(act, reference, date) is not { } text) continue;
                var line = $"{code}: {reference.Display}: {text}";
                if (!points.Contains(line)) points.Add(line);
                if (points.Count == MaxReferencedPoints) return points;
            }
        }
        return points;
    }

    private async Task<(float[]? Query, IReadOnlyList<ChunkStore.Hit> Hits)> EmbedAndSearch(string act, string text, DateOnly date, int limit, CancellationToken ct)
    {
        var vector = (await embeddings.GenerateVectorAsync(text, cancellationToken: ct)).ToArray();
        return (vector, await store.NearestAsync(act, vector, date, limit, ct));
    }

    /// <summary>
    /// The parts of a long article that best match the question, up to <see cref="FragmentChars"/>, in the act's order,
    /// under a line that says these are parts. The article's chunks are ranked by the same two searches as the whole
    /// act (nearest embeddings and BM25), but over that article only, so a point deep in a long list (art. 21 ust. 1
    /// pkt 148 of the PIT act) can be picked though it was not among the act's top chunks.
    /// </summary>
    private string Fragments(Article article, string key, IReadOnlyList<string> matched, IReadOnlyList<ChunkStore.Hit> within,
        string searchText, DateOnly date, RetrievalSettings settings)
    {
        var lists = new List<(string Name, IReadOnlyList<string> Ids, double Weight)>();
        var nearest = within.Where(h => h.Article == key).Select(h => h.Id).ToList();
        if (nearest.Count > 0) lists.Add(("vector", nearest, 1.0));
        if (settings.Lexical)
        {
            var terms = library.Bm25.Search(searchText, 1000, id => library.Chunk(id) is { } c && c.Article == key && c.Validity.IsInForceOn(date));
            lists.Add(("lexical", terms.Select(h => h.Id).ToList(), settings.LexicalWeight));
        }
        var ranked = lists.Count > 0 ? RankFusion.Fuse(lists).Select(r => r.Id) : matched;

        var picked = new List<Chunk>();
        var used = 0;
        foreach (var chunk in ranked.Select(library.Chunk).OfType<Chunk>())
        {
            if (picked.Count > 0 && used + chunk.Body.Length > FragmentChars) continue;
            picked.Add(chunk);
            used += chunk.Body.Length;
        }
        var parts = picked.OrderBy(c => library.OrderOf(c.Id)).Select(c => c.Body);
        return $"[Art. {article.Number.ToDisplay()} is long: only the parts that best match this question follow.]\n" + string.Join("\n…\n", parts);
    }

    /// <summary>Chunks of the articles a text names, in force on the date; a named paragraph first.</summary>
    private IEnumerable<string> NamedChunks(string text, DateOnly date)
    {
        foreach (var reference in ArticleReference.Find(text))
        {
            // Several acts may have an article with this number: a name that isn't clear is no help.
            var found = library.FindInAll(reference.Article, date);
            if (found.Count != 1) continue;
            foreach (var id in ChunksOf(found[0].Act.KeyOf(found[0].Article), reference.Paragraph, date)) yield return id;
        }
    }

    /// <summary>The rewriter's named articles: "30c" or, in a library of several acts, "pit:30c".</summary>
    private IEnumerable<string> RewriteChunks(IReadOnlyList<string> articles, DateOnly date)
    {
        foreach (var name in articles)
        {
            var (code, number) = Act.Split(name.Trim());
            if (code.Length > 0)
            {
                if (library.Find(name.Trim(), date) is { } article && library.ActByCode(code) is { } act)
                {
                    foreach (var id in ChunksOf(act.KeyOf(article), null, date)) yield return id;
                }
                continue;
            }
            foreach (var id in NamedChunks("art. " + number, date)) yield return id;
        }
    }

    private IEnumerable<string> ChunksOf(string key, UnitNumber? paragraph, DateOnly date) =>
        library.Chunks
            .Where(c => c.Article == key && c.Validity.IsInForceOn(date))
            .OrderBy(c => paragraph is { } p && c.Paragraph == p.ToString() ? 0 : 1)
            .Select(c => c.Id);
}
