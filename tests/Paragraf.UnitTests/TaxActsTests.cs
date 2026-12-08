using Paragraf.Core.Law;

namespace Paragraf.UnitTests;

/// <summary>The tax acts in data/tax, parsed once for all tests as they read on <see cref="TaxActs.AsOf"/>.</summary>
public static class TaxCorpus
{
    private static readonly Lazy<IReadOnlyList<UnifiedTextParser.Result>> Parsed =
        new(() => TaxActs.Load(Path.Combine(KodeksPracy.RepoRoot(), "data"), TaxActs.AsOf));

    public static IReadOnlyList<UnifiedTextParser.Result> Results => Parsed.Value;
    public static Act Act(string code) => Parsed.Value.Single(r => r.Act.Code == code).Act;

    public static Article Article(string code, string number) =>
        Act(code).Find(UnitNumber.Parse(number), TaxActs.AsOf) ?? throw new InvalidOperationException($"{code}:{number} not parsed");

    public static string Ustep(string code, string article, string ustep) =>
        Article(code, article).Paragraphs.Single(p => p.Number == UnitNumber.Parse(ustep)).Text;
}

public class TaxActsTests(ITestOutputHelper output)
{
    [Fact]
    public void Reports_what_was_parsed()
    {
        foreach (var r in TaxCorpus.Results)
        {
            var articles = r.Act.Articles;
            var longest = articles.MaxBy(a => a.Render(TaxActs.AsOf).Length)!;
            output.WriteLine($"{r.Act.Code}: {articles.Count} articles ({articles.Count(a => a.Repealed)} repealed), " +
                $"{articles.Sum(a => a.Paragraphs.Count)} ustępy; changes in force {r.ChangesInForce}, not yet {r.ChangesNotYetInForce}, undated {r.ChangesWithoutDate}; " +
                $"longest art. {longest.Number.ToDisplay()} {longest.Render(TaxActs.AsOf).Length} chars; last art. {articles[^1].Number.ToDisplay()}");
        }
    }

    [Theory]
    [InlineData("pit", "1", "Ustawa reguluje opodatkowanie podatkiem dochodowym dochodów osób fizycznych")]
    [InlineData("vat", "113", "Zwalnia się od podatku sprzedaż dokonywaną przez podatnika")]
    [InlineData("sus", "18", "Podstawę wymiaru składek na ubezpieczenia emerytalne")]
    [InlineData("pit", "30c", "Podatek dochodowy od dochodów z pozarolniczej działalności")]
    public void Finds_articles_by_their_numbers(string code, string number, string start) =>
        Assert.StartsWith(start, TaxCorpus.Article(code, number) is var a && a.Paragraphs.Count > 0 ? a.Paragraphs[0].Text : a.Lead);

    [Fact]
    public void Applies_an_amendment_in_force_on_the_date()
    {
        // pit art. 31d ust. 4: "[W przypadku, o którym mowa w ust. 2,] <W przypadku wniosku składanego …>", from 1.10.2026.
        var ust4 = TaxCorpus.Ustep("pit", "31d", "4");
        Assert.StartsWith("W przypadku wniosku składanego przed złożeniem przez płatnika rocznej deklaracji", ust4);
        Assert.DoesNotContain("[", ust4);
        // ust. 2 of the same article is repealed from that date: the bracketed ustęp is gone.
        Assert.DoesNotContain(TaxCorpus.Article("pit", "31d").Paragraphs, p => p.Number == UnitNumber.Parse("2"));
    }

    [Fact]
    public void Cuts_the_margin_notes_out_of_the_text()
    {
        foreach (var r in TaxCorpus.Results)
        {
            foreach (var a in r.Act.Articles)
            {
                var text = a.Render(TaxActs.AsOf);
                Assert.False(text.Contains("wejdzie w życie z", StringComparison.Ordinal) && text.Contains("dn.", StringComparison.Ordinal),
                    $"{r.Act.Code}:{a.Key} keeps a margin note");
                Assert.DoesNotContain("©Kancelaria", text);
            }
        }
    }

    [Fact]
    public void Keeps_the_ustepy_of_an_article_in_order()
    {
        var a = TaxCorpus.Article("pit", "27");
        Assert.Equal(a.Paragraphs.Select(p => p.Number).Order().ToList(), a.Paragraphs.Select(p => p.Number).ToList());
        Assert.Contains(a.Paragraphs, p => p.Number == UnitNumber.Parse("1"));
    }

    [Fact]
    public void Leaves_footnotes_out_and_puts_back_the_space_after_nie()
    {
        var articles = TaxCorpus.Results.SelectMany(r => r.Act.Articles.Select(a => a.Render(TaxActs.AsOf))).ToList();
        Assert.True(articles.Count(t => t.Contains("Zmiany tekstu jednolitego wymienionej ustawy", StringComparison.Ordinal)) <= 1);
        Assert.StartsWith("Fakturę wystawia się nie później niż 15. dnia", TaxCorpus.Ustep("vat", "106i", "1"));
        Assert.DoesNotContain(articles, t => t.Contains("niepóźniej", StringComparison.Ordinal));
    }

    [Fact]
    public void Starts_an_ustep_whose_line_lost_its_indent()
    {
        // Pages with a table lose the indent: art. 27 ust. 1a–10 of the PIT act start at the margin after the tax scale.
        var a = TaxCorpus.Article("pit", "27");
        Assert.Contains(a.Paragraphs, p => p.Number == UnitNumber.Parse("8"));
        Assert.DoesNotContain("1a. (uchylony)", TaxCorpus.Ustep("pit", "27", "1"));
    }

    /// <summary>"…; 2a. (uchylony) 3. Podatnik…" inside one ustęp: the next ustęp was read as wrapped text.</summary>
    [Fact]
    public void Few_ustepy_swallow_the_next_one()
    {
        var pattern = new System.Text.RegularExpressions.Regex(@"(?<!\b(?:art|ust|pkt|poz|lit|nr|zm))[.:;)] (\d{1,3}[a-z]{0,3})\. (?:\(uchylony\)|[A-ZŁŚŻŹĆ])");
        var swallowed = new List<string>();
        foreach (var r in TaxCorpus.Results)
        {
            foreach (var a in r.Act.Articles)
            {
                foreach (var p in a.Paragraphs)
                {
                    foreach (System.Text.RegularExpressions.Match m in pattern.Matches(p.Text))
                    {
                        if (UnitNumber.TryParse(m.Groups[1].Value, out var n) && n.CompareTo(p.Number) > 0) swallowed.Add($"{r.Act.Code}:{a.Key} ust. {p.Number} ⊃ {n}");
                    }
                }
            }
        }
        output.WriteLine($"{swallowed.Count} swallowed: {string.Join("; ", swallowed.Take(60))}");
        Assert.True(swallowed.Count <= 3, $"{swallowed.Count} ustępy inside others: {string.Join("; ", swallowed.Take(20))}");
    }
}
