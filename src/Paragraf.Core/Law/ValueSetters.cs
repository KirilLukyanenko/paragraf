using System.Text.RegularExpressions;

namespace Paragraf.Core.Law;

/// <summary>
/// Provisions that set the value of a rate or an amount another article of the same act defines: "stawka podatku, o
/// której mowa w art. 41 ust. 1 i 13, art. 109 ust. 2, art. 110 …, wynosi 23 %" (VAT art. 146ef). Art. 41 ust. 1 still
/// reads "Stawka podatku wynosi 22 %"; the rate in force is in the transitional provision, which shares few words with
/// a question about the VAT rate. Search finds art. 41, and this index brings the provision that overrides it.
/// </summary>
public static partial class ValueSetters
{
    /// <summary>", o której mowa w art. 41 ust. 1 i 13, art. 109 ust. 2 …, wynosi" (or "wynoszą").</summary>
    [GeneratedRegex(@", o któr(?:ej|ym|ych) mowa w (?<refs>art\. \d+[a-z]{0,3}(?:,? (?:i |oraz )?(?:art\. |ust\. |pkt |lit\. )?\d*[a-z]{0,3})*)[^;:.%]{0,80}?, wynos(?:i|zą)\b")]
    private static partial Regex Setting();

    [GeneratedRegex(@"\bart\. (?<n>\d+[a-z]{0,3})")]
    private static partial Regex ArticleNumber();

    /// <summary>The numbers of the articles whose rate or amount the text sets.</summary>
    public static IReadOnlyList<UnitNumber> Targets(string text) =>
        Setting().Matches(Regex.Replace(text, @"\s+", " "))
            .SelectMany(m => ArticleNumber().Matches(m.Groups["refs"].Value))
            .Select(n => UnitNumber.TryParse(n.Groups["n"].Value, out var number) ? number : (UnitNumber?)null)
            .OfType<UnitNumber>()
            .Distinct()
            .ToList();

    [GeneratedRegex(@"do dnia (?<end>\d{1,2} \p{L}+ \d{4}) r\.")]
    private static partial Regex EndDate();

    /// <summary>
    /// Whether a setter may still apply on the date. One whose every period ended ("od dnia 1 stycznia 2005 r. do dnia
    /// 31 grudnia 2005 r. – 8,5 %", health act art. 242) does not; one with a period that ends on a condition ("do końca
    /// roku, w którym …", VAT art. 146ef) or with no end date may.
    /// </summary>
    public static bool MayApply(string text, DateOnly date)
    {
        var flat = Regex.Replace(text, @"\s+", " ");
        if (flat.Contains("do końca roku", StringComparison.Ordinal)) return true;
        var ends = EndDate().Matches(flat).Select(m => PolishDate.TryParse(m.Groups["end"].Value, out var d) ? d : (DateOnly?)null).OfType<DateOnly>().ToList();
        return ends.Count == 0 || ends.Any(e => e >= date);
    }

    /// <summary>The latest year a text names ("od dnia 1 stycznia 2024 r."): of two setters, the newer comes first.</summary>
    public static int LatestYear(string text) =>
        Regex.Matches(text, @"\b(?:19|20)\d{2}(?= r\.)").Select(m => int.Parse(m.Value)).DefaultIfEmpty(0).Max();

    /// <summary>The text a setter is read from: its opening words and its ustępy.</summary>
    public static string TextOf(Article article) =>
        string.Join('\n', article.Paragraphs.Where(p => !p.Repealed).Select(p => p.Text).Prepend(article.Lead));

    /// <summary>For each article of the act, the articles (all their versions) that set a value it defines.</summary>
    public static IReadOnlyDictionary<UnitNumber, IReadOnlyList<UnitNumber>> Index(Act act)
    {
        var index = new Dictionary<UnitNumber, List<UnitNumber>>();
        foreach (var setter in act.Articles.Where(a => !a.Repealed))
        {
            foreach (var target in Targets(TextOf(setter)).Where(t => t != setter.Number))
            {
                if (!index.TryGetValue(target, out var setters)) index[target] = setters = [];
                if (!setters.Contains(setter.Number)) setters.Add(setter.Number);
            }
        }
        return index.ToDictionary(e => e.Key, e => (IReadOnlyList<UnitNumber>)e.Value);
    }
}
