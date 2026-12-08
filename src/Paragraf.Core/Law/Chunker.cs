namespace Paragraf.Core.Law;

/// <summary>
/// A unit of search: one paragraph (ustęp) of an article, a whole article that has no paragraphs, or, for a paragraph
/// too long to embed and read whole (art. 21 ust. 1 of the PIT act lists 150 exemptions), a run of its points.
/// The answer model never sees chunks alone when it can see more: retrieval finds chunks, then the whole articles they
/// belong to go into the prompt ("small to big"), so a paragraph that says "w przypadkach określonych w § 1" arrives
/// with its § 1. An article too long for that arrives as the chunks that were found.
/// </summary>
/// <param name="Article">The article's key: bare for the Labour Code (<c>151^1</c>), with the act's code for the
/// tax acts (<c>pit:21</c>).</param>
public sealed record Chunk(
    string Id,
    string Article,
    string? Paragraph,
    Validity Validity,
    string Headings,
    string Body,
    string Content,
    bool Ustepy = false)
{
    /// <summary>"art. 151¹ § 1" or "art. 30c ust. 1" — how people cite it.</summary>
    public string Citation
    {
        get
        {
            var article = $"art. {UnitNumber.Parse(Act.Split(Article).Number).ToDisplay()}";
            if (Paragraph is null) return article;
            var paragraph = UnitNumber.Parse(Paragraph).ToDisplay();
            return Ustepy ? $"{article} ust. {paragraph}" : $"{article} § {paragraph}";
        }
    }
}

public static class Chunker
{
    /// <summary>A paragraph longer than this is split into runs of its points. No paragraph of the Labour Code is.</summary>
    public const int MaxChunkChars = 4000;

    /// <summary>How much of a split paragraph's opening words each run repeats, so it says what the list is of.</summary>
    private const int IntroChars = 400;

    public static IReadOnlyList<Chunk> Chunk(Act act)
    {
        var chunks = new List<Chunk>();
        foreach (var article in act.Articles.Where(a => !a.Repealed))
        {
            var headings = string.Join(" › ", article.Headings);
            var head = $"Art. {article.Number.ToDisplay()}.";
            if (article.Paragraphs.Count == 0)
            {
                Add(chunks, act, article, null, article.Validity, headings, head, article.Lead);
                continue;
            }
            foreach (var paragraph in article.Paragraphs.Where(p => !p.Repealed))
            {
                var lead = string.IsNullOrEmpty(article.Lead) ? "" : article.Lead + " ";
                Add(chunks, act, article, paragraph.Number.ToString(), Intersect(article.Validity, paragraph.Validity), headings,
                    $"{head} {lead}{article.ParagraphLabel(paragraph.Number)}", paragraph.Text);
            }
        }
        return chunks;
    }

    private static void Add(List<Chunk> chunks, Act act, Article article, string? paragraph, Validity validity, string headings, string label, string text)
    {
        var id = paragraph is null ? article.Key : $"{article.Key}§{paragraph}";
        if (validity.From is { } from) id += $"@{from:yyyy-MM-dd}";
        else if (validity.Until is { } until) id += $"@until-{until:yyyy-MM-dd}";
        id = Act.Qualify(act.Code, id);
        var key = act.KeyOf(article);

        var parts = Split(text);
        for (var i = 0; i < parts.Count; i++)
        {
            var body = $"{label} {parts[i]}";
            // The headings travel with the text into the embedding: "Czas pracy › Praca w godzinach nadliczbowych"
            // says what a paragraph is about when its own words don't.
            var content = $"{act.Title} › {headings}\n{body}";
            chunks.Add(new Chunk(parts.Count == 1 ? id : $"{id}#{i + 1}", key, paragraph, validity, headings, body, content, article.Ustepy));
        }
    }

    /// <summary>
    /// How long a run of points may grow. Short runs keep a point's embedding about that point: art. 21 ust. 1 pkt 148
    /// of the PIT act (the exemption for the young) in a run of 4,000 characters is one exemption among a dozen.
    /// </summary>
    public const int PartChars = 1500;

    private static readonly System.Text.RegularExpressions.Regex PointStart = new(@"^\d+[a-z]*\)");

    /// <summary>
    /// The text whole, or, when it is too long, runs of its points, each after the opening words: "1. Wolne od podatku
    /// dochodowego są: … 148) przychody: a) … – otrzymane przez podatnika do ukończenia 26. roku życia …". A point
    /// ("148)" and its letters and tirets, one per line as the parsers keep them) is never cut, unless it alone is
    /// longer than <see cref="MaxChunkChars"/>; a run holds whole points up to <see cref="PartChars"/>.
    /// </summary>
    public static IReadOnlyList<string> Split(string text)
    {
        if (text.Length <= MaxChunkChars) return [text];
        var lines = text.Split('\n');
        var intro = lines[0].Length <= IntroChars ? lines[0] : lines[0][..IntroChars] + " …";

        var points = new List<List<string>>();
        foreach (var line in lines)
        {
            if (points.Count == 0 || PointStart.IsMatch(line)) points.Add([]);
            points[^1].Add(Cut(line));
        }

        var parts = new List<string>();
        var current = new System.Text.StringBuilder(Cut(lines[0]));
        var empty = false; // the run holds only the repeated opening words
        // The opening line starts the first run; lines under it before the first point come next.
        foreach (var piece in new[] { points[0].Skip(1).ToList() }.Concat(points.Skip(1)).SelectMany(Pieces))
        {
            if (piece.Length == 0) continue;
            if (!empty && current.Length + piece.Length + 1 > PartChars)
            {
                parts.Add(current.ToString());
                current.Clear().Append(intro).Append(" …");
                empty = true;
            }
            current.Append('\n').Append(piece);
            empty = false;
        }
        parts.Add(current.ToString());
        return parts;

        static string Cut(string line) => line.Length <= MaxChunkChars ? line : line[..MaxChunkChars] + " …";

        // A point whole, or, when it alone is too long, runs of its lines.
        static IEnumerable<string> Pieces(List<string> point)
        {
            var piece = new System.Text.StringBuilder();
            foreach (var line in point)
            {
                if (piece.Length > 0 && piece.Length + line.Length + 1 > MaxChunkChars)
                {
                    yield return piece.ToString();
                    piece.Clear();
                }
                if (piece.Length > 0) piece.Append('\n');
                piece.Append(line);
            }
            yield return piece.ToString();
        }
    }

    private static Validity Intersect(Validity a, Validity b) => new(
        Max(a.From, b.From),
        Min(a.Until, b.Until));

    private static DateOnly? Max(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : a > b ? a : b;
    private static DateOnly? Min(DateOnly? a, DateOnly? b) => a is null ? b : b is null ? a : a < b ? a : b;
}
