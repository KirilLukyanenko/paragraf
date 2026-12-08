using System.Text.RegularExpressions;
using Paragraf.Core.Law;

namespace Paragraf.Core.Answers;

/// <summary>
/// The articles a free-text answer names: "art. 129 § 1", "artykułu 154", "Article 36", "ст. 94³". Used for answers that
/// carry no structured citations, such as a plain chat's in the baseline eval. Keys as <see cref="UnitNumber.ToString"/>.
/// </summary>
public static partial class ArticleMentions
{
    public static HashSet<string> Find(string text) =>
        Mention().Matches(text)
            .Select(m => UnitNumber.TryParse(m.Groups["n"].Value, out var n) ? n.ToString() : null)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(
        @"(?:\bart(?:\.|ykuł\w*|icles?\b)|\bст\.|\bстатт\w*)\s*(?<n>\d{1,4}(?:[⁰¹²³⁴⁵⁶⁷⁸⁹]+[ᵃᵇᶜᵈᵉ]{0,2}|\^\d{1,2}[a-z]{0,2})?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex Mention();
}
