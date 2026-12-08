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

    public string Describe() => string.Join('+', new[]
    {
        Vector ? "vector" : null, Lexical ? $"bm25x{LexicalWeight}" : null, NamedArticles ? "named" : null, Rewrite ? "rewrite" : null,
    }.Where(s => s is not null)) + $"/k{Articles}";
}

/// <param name="Key">The article's key across acts: bare (<c>151^1</c>) or with the act's code (<c>pit:30c</c>).</param>
/// <param name="Text">What the model reads: the article as it reads on the date, or, for an article too long to read
/// whole, the chunks that were found, in the act's order.</param>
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
    UsageDetails? RewriteUsage);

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
    /// <summary>An article longer than this goes to the model as the chunks that were found, not whole. No article of
    /// the Labour Code is this long; art. 21 of the PIT act is 119,000 characters.</summary>
    public const int MaxArticleChars = 12_000;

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
            : Task.FromResult<IReadOnlyList<ChunkStore.Hit>>([]);
        var lexical = settings.Lexical
            ? library.Bm25.Search(searchText, settings.CandidatesPerList, id => library.Chunk(id)!.Validity.IsInForceOn(date)).Select(h => h.Id).ToList()
            : [];
        var vector = await vectorTask;

        if (settings.Vector) lists.Add(("vector", vector.Select(h => h.Id).ToList(), 1.0));
        if (settings.Lexical) lists.Add(("lexical", lexical, settings.LexicalWeight));
        if (settings.NamedArticles)
        {
            var named = NamedChunks(question, date).Concat(rewrite is null ? [] : RewriteChunks(rewrite.Articles, date)).Distinct().ToList();
            // A named article is what the user asked about: it outranks anything a search can find.
            if (named.Count > 0) lists.Add(("named", named, 3.0));
        }

        var fused = RankFusion.Fuse(lists);
        var articles = new List<RetrievedArticle>();
        foreach (var group in fused.GroupBy(r => library.Chunk(r.Id)?.Article))
        {
            if (group.Key is null) continue;
            var article = library.Find(group.Key, date);
            if (article is null || article.Repealed) continue;
            var matched = group.Select(r => r.Id).ToList();
            articles.Add(new RetrievedArticle(article, matched, group.Max(r => r.Score), group.Key, Fragments(article, matched, date)));
        }
        var top = articles.OrderByDescending(a => a.Score).Take(settings.Articles).ToList();
        return new Retrieval(top, fused, rewrite, watch.Elapsed, rewriteUsage);
    }

    private async Task<IReadOnlyList<ChunkStore.Hit>> EmbedAndSearch(string act, string text, DateOnly date, int limit, CancellationToken ct)
    {
        var vector = await embeddings.GenerateVectorAsync(text, cancellationToken: ct);
        return await store.NearestAsync(act, vector.ToArray(), date, limit, ct);
    }

    /// <summary>
    /// The article whole when it is short enough (null: render it), else the matched chunks in the act's order, under
    /// a line that says these are parts.
    /// </summary>
    private string? Fragments(Article article, IReadOnlyList<string> matched, DateOnly date)
    {
        var whole = article.Render(date);
        if (whole.Length <= MaxArticleChars) return null;
        var parts = matched.Select(library.Chunk).OfType<Chunk>().OrderBy(c => library.OrderOf(c.Id)).Select(c => c.Body);
        return $"[Art. {article.Number.ToDisplay()} is long: only the parts found for this question follow.]\n" + string.Join("\n…\n", parts);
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
