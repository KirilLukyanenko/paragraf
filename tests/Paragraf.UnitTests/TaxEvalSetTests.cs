using System.Text.Json;
using System.Text.RegularExpressions;
using Paragraf.Core.Law;

namespace Paragraf.UnitTests;

/// <summary>
/// The tax eval set (evals/tax.jsonl) checked against the acts as parsed: every expected unit exists on the date, and
/// every evidence quote is in one of the expected articles. A question that cites a wrong ustęp, or a quote that the
/// parser lost, fails here before any model sees it.
/// </summary>
public partial class TaxEvalSetTests
{
    private sealed record Unit(string Act, string Article, string? Paragraph);

    private sealed record Question(string Id, string Category, IReadOnlyList<Unit> Expected, IReadOnlyList<string> Evidence, IReadOnlyList<string> Points);

    private static readonly Lazy<IReadOnlyList<Question>> Questions = new(() =>
        File.ReadLines(Path.Combine(KodeksPracy.RepoRoot(), "evals", "tax.jsonl"))
            .Where(l => l.Trim().Length > 0)
            .Select(l =>
            {
                var e = JsonDocument.Parse(l).RootElement;
                return new Question(
                    e.GetProperty("id").GetString()!,
                    e.GetProperty("category").GetString()!,
                    e.GetProperty("expected").EnumerateArray().Select(u => new Unit(
                        u.GetProperty("act").GetString()!,
                        u.GetProperty("article").GetString()!,
                        u.TryGetProperty("paragraph", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null)).ToList(),
                    e.GetProperty("evidence").EnumerateArray().Select(x => x.GetString()!).ToList(),
                    e.GetProperty("answer_points").EnumerateArray().Select(x => x.GetString()!).ToList());
            })
            .ToList());

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    private static string Normalize(string s) => Spaces().Replace(s, " ").Trim();

    [Fact]
    public void Every_expected_unit_exists_on_the_date()
    {
        var missing = new List<string>();
        foreach (var q in Questions.Value)
        {
            foreach (var u in q.Expected)
            {
                var article = TaxCorpus.Act(u.Act).Find(UnitNumber.Parse(u.Article), TaxActs.AsOf);
                if (article is null || article.Repealed) missing.Add($"{q.Id}: {u.Act}:{u.Article}");
                else if (u.Paragraph is { } p && article.Paragraphs.All(x => x.Number != UnitNumber.Parse(p))) missing.Add($"{q.Id}: {u.Act}:{u.Article} ust. {p}");
            }
        }
        Assert.True(missing.Count == 0, string.Join("; ", missing));
    }

    [Fact]
    public void Every_evidence_quote_is_in_an_expected_article()
    {
        var lost = new List<string>();
        foreach (var q in Questions.Value)
        {
            var texts = q.Expected.Select(u => TaxCorpus.Act(u.Act).Find(UnitNumber.Parse(u.Article), TaxActs.AsOf)?.Render(TaxActs.AsOf))
                .OfType<string>().Select(Normalize).ToList();
            foreach (var quote in q.Evidence)
            {
                if (!texts.Any(t => t.Contains(Normalize(quote), StringComparison.Ordinal))) lost.Add($"{q.Id}: „{quote}”");
            }
        }
        Assert.True(lost.Count == 0, string.Join("\n", lost));
    }

    [Fact]
    public void Answerable_questions_have_evidence_and_points_and_the_rest_have_no_units()
    {
        foreach (var q in Questions.Value)
        {
            Assert.NotEmpty(q.Points);
            if (q.Category is "not_in_sources" or "out_of_domain") Assert.Empty(q.Expected);
            if (q.Expected.Count > 0) Assert.NotEmpty(q.Evidence);
        }
        Assert.Equal(Questions.Value.Count, Questions.Value.Select(q => q.Id).Distinct().Count());
    }
}
