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
    [InlineData("pp", "24", "Zawieszenie wykonywania działalności gospodarczej oraz")]
    [InlineData("pp", "25", "W okresie zawieszenia wykonywania działalności gospodarczej")]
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

public class LongParagraphChunkTests
{
    [Fact]
    public void A_long_list_is_split_between_points_and_never_inside_one()
    {
        var text = TaxCorpus.Ustep("pit", "21", "1");
        var parts = Chunker.Split(text);
        Assert.True(parts.Count > 50, $"{parts.Count} parts");
        Assert.All(parts, p => Assert.True(p.Length <= Chunker.MaxChunkChars + 500, $"{p.Length} characters"));
        Assert.All(parts.Skip(1), p => Assert.StartsWith("Wolne od podatku dochodowego są:", p));

        // The exemption for the young: its letters and its closing words stay with "148)".
        var young = Assert.Single(parts, p => p.Contains("\n148) przychody:", StringComparison.Ordinal));
        Assert.Contains("e) z zasiłku macierzyńskiego", young);
        Assert.Contains("– otrzymane przez podatnika do ukończenia 26. roku życia, do wysokości nieprzekraczającej w roku podatkowym kwoty 85 528 zł;", young);

        // Nothing is lost: every line of the paragraph is in some part.
        foreach (var line in text.Split('\n').Skip(1).Where(l => l.Length is > 0 and <= Chunker.MaxChunkChars))
        {
            Assert.Contains(parts, p => p.Contains(line, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void A_paragraph_short_enough_is_one_chunk() =>
        Assert.Single(Chunker.Split(TaxCorpus.Ustep("vat", "113", "1")));
}

public class SpentProvisionTests(ITestOutputHelper output)
{
    [Fact]
    public void A_provision_for_a_closed_period_stops_applying_after_it()
    {
        var vat = TaxCorpus.Act("vat");
        // "W roku 2023:" and "W okresie od dnia 1 stycznia 2011 r. do dnia 31 grudnia 2018 r.": spent now, found then.
        Assert.Null(vat.Find(UnitNumber.Parse("146ea"), TaxActs.AsOf));
        Assert.NotNull(vat.Find(UnitNumber.Parse("146ea"), new DateOnly(2023, 6, 1)));
        Assert.Null(vat.Find(UnitNumber.Parse("146a"), TaxActs.AsOf));
        Assert.NotNull(vat.Find(UnitNumber.Parse("146a"), new DateOnly(2018, 12, 31)));
        // The 23 % in force today: its period ends on a condition, so it stays open.
        Assert.NotNull(vat.Find(UnitNumber.Parse("146ef"), TaxActs.AsOf));
        Assert.NotNull(vat.Find(UnitNumber.Parse("41"), TaxActs.AsOf));
    }

    [Fact]
    public void Reports_every_spent_provision()
    {
        var spent = TaxCorpus.Results.SelectMany(r => r.Act.Articles.Where(a => !a.Repealed).SelectMany(a =>
            (a.Validity.Until is { } until ? [$"{r.Act.Code}:{a.Key} until {until:yyyy-MM-dd}"] : Array.Empty<string>())
            .Concat(a.Paragraphs.Where(p => p.Validity.Until is not null && a.Validity.Until is null)
                .Select(p => $"{r.Act.Code}:{a.Key} ust. {p.Number} until {p.Validity.Until:yyyy-MM-dd}")))).ToList();
        foreach (var s in spent) output.WriteLine(s);
        Assert.InRange(spent.Count, 2, 60);
    }

    [Theory]
    [InlineData("W roku 2023:", "2024-01-01")]
    [InlineData("W okresie od dnia 1 stycznia 2011 r. do dnia 31 grudnia 2018 r., z zastrzeżeniem art. 146f:", "2019-01-01")]
    [InlineData("W okresie od dnia 1 stycznia 2024 r. do końca roku, w którym suma wydatków", null)]
    [InlineData("W roku podatkowym podatnik", null)]
    public void The_period_is_read_from_the_opening_words(string text, string? spent) =>
        Assert.Equal(spent is null ? null : DateOnly.Parse(spent), UnifiedTextParser.SpentFrom(text));
}

public class ValueSetterTests(ITestOutputHelper output)
{
    [Fact]
    public void The_VAT_rate_in_force_is_found_from_art_41()
    {
        var index = ValueSetters.Index(TaxCorpus.Act("vat"));
        var setters = index[UnitNumber.Parse("41")].Select(n => n.ToString()).ToList();
        output.WriteLine(string.Join(", ", setters));
        Assert.Contains("146ef", setters);
        Assert.Contains("146ea", setters); // spent now (W roku 2023), so search drops it by date
    }

    [Fact]
    public void Reports_every_setter()
    {
        foreach (var r in TaxCorpus.Results)
        {
            foreach (var (target, setters) in ValueSetters.Index(r.Act).OrderBy(e => e.Key))
            {
                var live = setters.Where(s => r.Act.Find(s, TaxActs.AsOf) is { } a && ValueSetters.MayApply(ValueSetters.TextOf(a), TaxActs.AsOf)).ToList();
                output.WriteLine($"{r.Act.Code}:{target} <- {string.Join(", ", setters)} (in force: {string.Join(", ", live)})");
            }
        }
    }

    [Fact]
    public void Only_a_value_set_for_another_article_counts() =>
        Assert.Equal(["41", "109"], ValueSetters.Targets(
            "1) stawka podatku, o której mowa w art. 41 ust. 1 i 13, art. 109 ust. 2, wynosi 23 %; " +
            "2) podatnik, o którym mowa w art. 15, składa deklarację.").Select(n => n.ToString()));
}

public class PointReferenceTests
{
    [Fact]
    public void Finds_points_with_and_and_skips_other_acts()
    {
        var found = PointReferences.Find("ubezpieczonych, o których mowa w art. 6 ust. 1 pkt 5 i 5a, oraz art. 13 pkt 8 ustawy z dnia 1 lipca");
        Assert.Equal(["art. 6 ust. 1 pkt 5", "art. 6 ust. 1 pkt 5a"], found.Select(r => r.Display));
    }

    [Fact]
    public void A_reference_without_an_article_is_to_the_article_it_is_in_and_a_range_counts_each_point()
    {
        var text = "suma przychodów zwolnionych na podstawie ust. 1 pkt 148 i 152–154 nie może";
        Assert.Empty(PointReferences.Find(text));
        Assert.Equal(["art. 21 ust. 1 pkt 148", "art. 21 ust. 1 pkt 152", "art. 21 ust. 1 pkt 153", "art. 21 ust. 1 pkt 154"],
            PointReferences.Find(text, "21").Select(r => r.Display));
        Assert.Equal(["art. 13 pkt 8"], PointReferences.Find("z umów zlecenia, o których mowa w art. 13 pkt 8", "21").Select(r => r.Display));
    }

    [Fact]
    public void Resolves_the_relief_for_the_young_with_its_closing_words()
    {
        var text = PointReferences.Resolve(TaxCorpus.Act("pit"), new PointReferences.Reference("21", "1", "148"), TaxActs.AsOf);
        Assert.NotNull(text);
        Assert.Contains("ze stosunku służbowego, stosunku pracy", text);
        Assert.Contains("do ukończenia 26. roku życia", text);
    }

    [Fact]
    public void Resolves_who_art_18_ust_8_of_the_social_insurance_act_covers()
    {
        var sus = TaxCorpus.Act("sus");
        var text = PointReferences.Resolve(sus, new PointReferences.Reference("6", "1", "5"), TaxActs.AsOf);
        Assert.StartsWith("osobami prowadzącymi pozarolniczą działalność", text);
        Assert.Null(PointReferences.Resolve(sus, new PointReferences.Reference("6", "1", "999"), TaxActs.AsOf));
    }
}
