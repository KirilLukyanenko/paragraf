namespace Paragraf.Core.Law;

/// <summary>
/// The tax and social insurance acts a sole trader (JDG) deals with, and Prawo przedsiębiorców (starting,
/// suspending and resuming a business), as unified texts in <c>data/tax</c>
/// (see its SOURCE.md). Codes are the prefixes of their keys: <c>pit:30c</c>, <c>vat:113</c>.
/// </summary>
public static class TaxActs
{
    public sealed record Entry(string Code, string File, string Eli, string Title, string ShortName);

    public static readonly IReadOnlyList<Entry> All =
    [
        new("pit", "pit.txt", "DU/1991/350", "Ustawa o podatku dochodowym od osób fizycznych", "ustawa o PIT"),
        new("ryczalt", "ryczalt.txt", "DU/1998/930", "Ustawa o zryczałtowanym podatku dochodowym od niektórych przychodów osiąganych przez osoby fizyczne", "ustawa o ryczałcie"),
        new("vat", "vat.txt", "DU/2004/535", "Ustawa o podatku od towarów i usług", "ustawa o VAT"),
        new("sus", "sus.txt", "DU/1998/887", "Ustawa o systemie ubezpieczeń społecznych", "ustawa o systemie ubezpieczeń społecznych"),
        new("zdrow", "zdrow.txt", "DU/2004/2135", "Ustawa o świadczeniach opieki zdrowotnej finansowanych ze środków publicznych", "ustawa o świadczeniach opieki zdrowotnej"),
        new("pp", "pp.txt", "DU/2018/646", "Ustawa – Prawo przedsiębiorców", "Prawo przedsiębiorców"),
    ];

    /// <summary>The date the tax corpus is read on: after every unified text's own date (the latest is 2026-11-26).</summary>
    public static readonly DateOnly AsOf = new(2026, 12, 8);

    public static Entry ByCode(string code) => All.First(e => e.Code == code);

    public static IReadOnlyList<UnifiedTextParser.Result> Load(string dataDirectory, DateOnly asOf) =>
        All.Select(e => UnifiedTextParser.Parse(
                System.IO.File.ReadAllText(Path.Combine(dataDirectory, "tax", e.File)), e.Code, e.Eli, e.Title, asOf))
            .ToList();
}
