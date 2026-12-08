using Paragraf.Core.Answers;

namespace Paragraf.UnitTests;

public class ArticleMentionsTests
{
    [Theory]
    [InlineData("Zgodnie z art. 129 § 1 Kodeksu pracy czas pracy…", "129")]
    [InlineData("na podstawie artykułu 154 KP", "154")]
    [InlineData("Under Article 36 of the Labour Code", "36")]
    [InlineData("mobbing (art. 94³)", "94^3")]
    [InlineData("art.151¹ § 1", "151^1")]
    [InlineData("art. 18³ᵈ", "18^3d")]
    [InlineData("відповідно до ст. 30 § 2¹", "30")]
    [InlineData("Стаття 152 Кодексу праці", "152")]
    public void Finds_the_article_in_any_spelling(string text, string key) =>
        Assert.Equal([key], ArticleMentions.Find(text));

    [Fact]
    public void Finds_every_article_once()
    {
        var found = ArticleMentions.Find("Art. 154 mówi o wymiarze, a art. 155 o proporcji; zob. też art. 154 § 2.");
        Assert.Equal(["154", "155"], found.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Pracujesz 8 godzin dziennie i 40 tygodniowo.")]
    [InlineData("The party started at 5.")]
    [InlineData("§ 2 mówi inaczej")]
    public void Finds_nothing_without_an_article(string text) => Assert.Empty(ArticleMentions.Find(text));
}
