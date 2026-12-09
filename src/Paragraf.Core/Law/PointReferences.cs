using System.Text.RegularExpressions;

namespace Paragraf.Core.Law;

/// <summary>
/// Points of another article that a provision refers to by number: "ubezpieczonych, o których mowa w art. 6 ust. 1
/// pkt 5 i 5a". The provision does not say who that is; art. 6 ust. 1 pkt 5 does ("osobami prowadzącymi pozarolniczą
/// działalność"). Without it a model guessed which of art. 18 ust. 7 (the minimum wage) and ust. 8 (60 % of the
/// forecast average wage) covers a sole trader, and guessed wrong.
/// </summary>
public static partial class PointReferences
{
    /// <summary>A point of an article of the same act: <c>art. 6 ust. 1 pkt 5</c>.</summary>
    public sealed record Reference(string Article, string? Paragraph, string Point)
    {
        public string Display => Paragraph is null ? $"art. {Article} pkt {Point}" : $"art. {Article} ust. {Paragraph} pkt {Point}";
    }

    /// <summary>A point's text, cut to this length: it is there to say what a reference covers, not to be read whole.</summary>
    public const int MaxPointChars = 800;

    /// <summary>
    /// References to points in a text, in order, each once. A reference followed by another act's name ("art. 13 pkt 8
    /// ustawy z dnia …", "Kodeksu pracy") is left out: it is not to this act. "ust. 1 pkt 148" with no article is to the
    /// article the text is from, <paramref name="article"/>; without it such references are left out. A range of points
    /// ("pkt 148 i 152–154") counts each point in it.
    /// </summary>
    public static IReadOnlyList<Reference> Find(string text, string? article = null)
    {
        var found = new List<Reference>();
        foreach (Match m in Pattern().Matches(text))
        {
            if (OtherAct().IsMatch(text.AsSpan(m.Index + m.Length))) continue;
            var target = m.Groups["art"].Success ? m.Groups["art"].Value : article;
            if (target is null) continue;
            var paragraph = m.Groups["ust"].Success ? m.Groups["ust"].Value : null;
            foreach (var point in Points(m.Groups["pts"].Value))
            {
                var reference = new Reference(target, paragraph, point);
                if (!found.Contains(reference)) found.Add(reference);
            }
        }
        return found;
    }

    private static IEnumerable<string> Points(string list)
    {
        foreach (Match item in Item().Matches(list))
        {
            if (item.Groups["to"].Success && int.TryParse(item.Groups["from"].Value, out var from)
                && int.TryParse(item.Groups["to"].Value, out var to) && to > from && to - from <= 10)
            {
                for (var n = from; n <= to; n++) yield return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                yield return item.Groups["from"].Value;
            }
        }
    }

    /// <summary>
    /// The point's own words as the act reads on the date, with its letters, cut to <see cref="MaxPointChars"/>; null
    /// when the act has no such point.
    /// </summary>
    public static string? Resolve(Act act, Reference reference, DateOnly date)
    {
        if (!UnitNumber.TryParse(reference.Article, out var number) || act.Find(number, date) is not { Repealed: false } article) return null;
        string text;
        if (reference.Paragraph is null)
        {
            text = article.Lead;
        }
        else
        {
            if (!UnitNumber.TryParse(reference.Paragraph, out var ust)) return null;
            var paragraph = article.ParagraphsOn(date).FirstOrDefault(p => p.Number.Equals(ust) && !p.Repealed);
            if (paragraph is null) return null;
            text = paragraph.Text;
        }

        var lines = text.Split('\n');
        var start = Array.FindIndex(lines, l => l.StartsWith(reference.Point + ")", StringComparison.Ordinal));
        if (start < 0) return null;
        var point = new List<string> { lines[start][(reference.Point.Length + 1)..].Trim() };
        for (var i = start + 1; i < lines.Length && !PointStart().IsMatch(lines[i]); i++) point.Add(lines[i].Trim());
        var joined = string.Join(' ', point).Trim();
        if (joined.Length == 0 || joined.StartsWith("(uchylony)", StringComparison.Ordinal)) return null;
        return joined.Length <= MaxPointChars ? joined : joined[..MaxPointChars] + " …";
    }

    [GeneratedRegex(@"(?:\bart\.\s*(?<art>\d+[a-z]*)(?:\s+ust\.\s*(?<ust>\d+[a-z]*))?|(?<!\bart\.\s*\d+[a-z]*\s+)\bust\.\s*(?<ust>\d+[a-z]*))\s+pkt\s+(?<pts>\d+[a-z]*(?:\s*(?:,|[–-]|\bi\b|\boraz\b|\blub\b|\balbo\b)\s*\d+[a-z]*)*)")]
    private static partial Regex Pattern();

    [GeneratedRegex(@"(?<from>\d+[a-z]*)(?:\s*[–-]\s*(?<to>\d+))?")]
    private static partial Regex Item();

    [GeneratedRegex(@"^\s*(?:lit\.\s*\w+\s*)?(?:tiret\s*\w+\s*)?(?:ustawy|Kodeksu|rozporządzenia|dyrektywy|Ordynacji|Prawa|kodeksu)")]
    private static partial Regex OtherAct();

    [GeneratedRegex(@"^\d+[a-z]*\)")]
    private static partial Regex PointStart();
}
