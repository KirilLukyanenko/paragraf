using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Paragraf.Core.Law;

/// <summary>
/// Parses a <i>tekst ujednolicony</i> of the Chancellery of the Sejm (the tax acts) into articles and ustępy, as the law
/// reads on one date.
/// </summary>
/// <remarks>
/// The layout differs from the Dziennik Ustaw text of the Labour Code:
/// <list type="bullet">
/// <item>each page ends with the text's date and "©Kancelaria Sejmu s. N/M";</item>
/// <item>paragraphs are ustępy written "2." (with letters: "1a."), not "§ 2.", and articles number with letters
/// ("Art. 30c.");</item>
/// <item>an amendment not yet in force on the text's date shows the old words in [brackets], the new words in
/// &lt;angle brackets&gt;, and a note in the right margin: "Zmiana w ust. 4 w art. 31d wejdzie w życie z dn.
/// 1.10.2026 r.".</item>
/// </list>
/// The margin notes are cut from the text, and each bracketed pair is resolved for <c>asOf</c> by the date of the
/// nearest note: in force then, the new words stay; not yet, the old ones. So every article has one version
/// (<see cref="Validity.Always"/>) and the act's <see cref="Act.StateOfLaw"/> is that date.
/// </remarks>
public static partial class UnifiedTextParser
{
    /// <summary>Where the right margin starts: text after a gap of 3+ spaces at this column or later is a note.</summary>
    public const int MarginColumn = 70;

    public sealed record Result(Act Act, int ChangesInForce, int ChangesNotYetInForce, int ChangesWithoutDate);

    public static Result Parse(string text, string code, string eli, string title, DateOnly asOf)
    {
        var raw = text.Replace("\r\n", "\n").Split('\n');
        var end = Array.FindIndex(raw, l => AnnexStart().IsMatch(l));
        if (end < 0) end = raw.Length;

        // 1. Page furniture out, margin notes aside (with the line they sit on).
        var main = new List<string>();
        var notes = new List<(int Line, string Text)>();
        for (var i = 0; i < end; i++)
        {
            var line = raw[i];
            if (Footer().IsMatch(line) || DateLine().IsMatch(line)) continue;
            // A footnote ("15) Zmiany tekstu jednolitego wymienionej ustawy zostały ogłoszone …") runs to the page's footer.
            if (Footnote().IsMatch(line) && Array.FindIndex(raw, i, Math.Min(40, end - i), l => Footer().IsMatch(l)) is var footer and >= 0)
            {
                i = footer;
                continue;
            }
            var (body, note) = SplitMargin(line);
            if (note is not null) notes.Add((main.Count, note));
            main.Add(body);
        }

        // 2. Notes run over several lines: join the neighbours into one note per change, and read its date.
        var dated = new List<(int Line, DateOnly Date)>();
        for (var i = 0; i < notes.Count;)
        {
            var j = i;
            var sb = new StringBuilder(notes[i].Text);
            while (j + 1 < notes.Count && notes[j + 1].Line - notes[j].Line <= 2 && !NoteStart().IsMatch(notes[j + 1].Text))
            {
                j++;
                sb.Append(' ').Append(notes[j].Text);
            }
            if (NoteDate().Match(sb.ToString()) is { Success: true } m)
            {
                var date = new DateOnly(int.Parse(m.Groups["y"].Value), int.Parse(m.Groups["m"].Value), int.Parse(m.Groups["d"].Value));
                dated.Add(((notes[i].Line + notes[j].Line) / 2, date));
            }
            i = j + 1;
        }

        // 3. Resolve [old] <new> pairs for the date. References to superscript units of other acts ("art. 302[1]")
        //    use brackets too: they become carets first, so they are not taken for changes.
        var joined = string.Join('\n', main);
        joined = BracketSuperscript().Replace(joined, "$1^$2");
        var lineStarts = LineStarts(joined);
        int inForce = 0, notYet = 0, undated = 0;
        string Resolve(Match m, bool isOld)
        {
            var line = LineOf(lineStarts, m.Index);
            DateOnly? date = dated.Count == 0 ? null : dated.MinBy(d => Math.Abs(d.Line - line)).Date;
            var applies = date is { } d && d <= asOf;
            if (date is null) undated++;
            else if (applies) inForce++;
            else notYet++;
            // Keep the line breaks inside a removed span, so the lines stay where the notes said they were.
            var keep = isOld ? !applies : applies;
            var inner = m.Groups[1].Value;
            return keep ? inner : new string('\n', inner.Count(c => c == '\n'));
        }
        joined = OldWords().Replace(joined, m => Resolve(m, isOld: true));
        lineStarts = LineStarts(joined);
        joined = NewWords().Replace(joined, m => Resolve(m, isOld: false));
        // The PDFs lose the space in "nie później", "nie niższa" (nie before a comparative is written apart).
        joined = GluedNie().Replace(joined, "nie ");
        // Each pair was counted twice (old and new); a lone [..] or <..> once. Report pairs, rounded up.
        var lines = joined.Split('\n');

        // 4. Articles, ustępy and headings.
        var start = Array.FindIndex(lines, l => HeadingPattern().IsMatch(l.Trim()) || FirstArticle().IsMatch(l));
        if (start < 0) throw new FormatException($"No body found in {eli}.");
        var builder = new Builder();
        var previous = "";
        for (var i = start; i < lines.Length; previous = lines[i].Trim().Length > 0 ? lines[i].Trim() : previous, i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            if (trimmed.Length == 0) { builder.Blank(); continue; }
            if (HeadingPattern().IsMatch(trimmed)) { builder.StartHeading(trimmed); continue; }
            if (ArticleRange().IsMatch(line)) { builder.SkipRange(); continue; }
            // Articles and ustępy start on indented lines. Some pages (those with a table) lose the indent: there a
            // line at the margin starts one only after a finished sentence, and an ustęp only with the very next number.
            var afterSentence = SentenceEnd().IsMatch(previous) && !AbbreviationEnd().IsMatch(previous);
            var indented = Indent(line) >= 3;
            // After a table ("… 32 % nadwyżki ponad 120 000 zł", then a blank line) no sentence ends.
            var afterBreak = afterSentence || (i > start && lines[i - 1].Trim().Length == 0 && !AbbreviationEnd().IsMatch(previous));
            // An article starts on an indented line too; "Art. 12" at the margin is a wrapped reference.
            if ((indented || afterSentence) && ArticleStart().Match(line) is { Success: true } article
                && UnitNumber.TryParse(article.Groups["n"].Value, out var articleNumber)
                && builder.AcceptsArticle(articleNumber))
            {
                builder.StartArticle(articleNumber);
                var rest = article.Groups["rest"].Value;
                if (UstepStart().Match(rest) is { Success: true } inline && UnitNumber.TryParse(inline.Groups["n"].Value, out var first))
                {
                    builder.StartParagraph(first);
                    rest = inline.Groups["rest"].Value;
                }
                builder.Text(rest);
                continue;
            }
            // An ustęp starts on an indented line; wrapped text and list items start at the margin.
            if (UstepStart().Match(trimmed) is { Success: true } ustep
                && UnitNumber.TryParse(ustep.Groups["n"].Value, out var number)
                && (indented
                    ? builder.AcceptsParagraph(number)
                    : afterBreak && builder.IsNextParagraph(number) && ProvisionStart().IsMatch(ustep.Groups["rest"].Value)))
            {
                builder.StartParagraph(number);
                builder.Text(ustep.Groups["rest"].Value);
                continue;
            }
            builder.Text(trimmed);
        }
        var act = new Act(eli, title, asOf, builder.Finish(), code);
        return new Result(act, (inForce + 1) / 2, (notYet + 1) / 2, (undated + 1) / 2);
    }

    private static (string Body, string? Note) SplitMargin(string line)
    {
        var indent = Indent(line);
        if (indent >= MarginColumn) return ("", line.Trim());
        var gap = MarginGap().Match(line);
        if (gap.Success && gap.Index + gap.Length >= MarginColumn) return (line[..gap.Index], line[(gap.Index + gap.Length)..].Trim());
        return (line.TrimEnd(), null);
    }

    private static int Indent(string line)
    {
        var i = 0;
        while (i < line.Length && line[i] == ' ') i++;
        return i == line.Length ? 0 : i;
    }

    private static int[] LineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++) if (text[i] == '\n') starts.Add(i + 1);
        return starts.ToArray();
    }

    private static int LineOf(int[] starts, int index)
    {
        var at = Array.BinarySearch(starts, index);
        return at >= 0 ? at : ~at - 1;
    }

    [GeneratedRegex(@"^W roku (?<year>\d{4})\b")]
    private static partial Regex InYear();

    [GeneratedRegex(@"^W okresie od dnia \d{1,2} \p{L}+ \d{4} r\. do dnia (?<end>\d{1,2} \p{L}+ \d{4}) r\.")]
    private static partial Regex InPeriod();

    /// <summary>
    /// The day a provision stops applying, when it opens with a closed period of its own: "W roku 2023: 1) stawka
    /// podatku … wynosi 23 %" (VAT art. 146ea) or "W okresie od dnia 1 stycznia 2011 r. do dnia 31 grudnia 2018 r."
    /// (art. 146a). The unified text still prints these, and a search for the VAT rate finds them first; the rate in
    /// force is in art. 146ef, whose period ends on a condition ("do końca roku, w którym …") and so stays open.
    /// </summary>
    public static DateOnly? SpentFrom(string text)
    {
        if (InYear().Match(text) is { Success: true } year) return new DateOnly(int.Parse(year.Groups["year"].Value) + 1, 1, 1);
        if (InPeriod().Match(text) is { Success: true } period && PolishDate.TryParse(period.Groups["end"].Value, out var end)) return end.AddDays(1);
        return null;
    }

    private static Validity Until(DateOnly? spent) => spent is { } day ? new Validity(null, day) : Validity.Always;

    [GeneratedRegex(@"^\s*©Kancelaria Sejmu\s+s\.\s*\d+/\d+\s*$")]
    private static partial Regex Footer();

    [GeneratedRegex(@"^\s*\d{4}-\d{2}-\d{2}\s*$")]
    private static partial Regex DateLine();

    [GeneratedRegex(@"^\s*Załącznik(?:i)?(?:\s+nr\s+\d+\w*)?\s*$")]
    private static partial Regex AnnexStart();

    /// <summary>The last gap of 3+ spaces before trailing text: where a margin note starts.</summary>
    [GeneratedRegex(@" {3,}(?=\S[^ ]*(?: {1,2}\S+)*\s*$)")]
    private static partial Regex MarginGap();

    /// <summary>A note opens with what it is about: "Zmiana …", "Przepis …", "Uchylenie …", "Dodanie …".</summary>
    [GeneratedRegex(@"^(?:Zmiana|Zmiany|Przepis|Przepisy|Uchylenie|Dodanie|Art\.)")]
    private static partial Regex NoteStart();

    [GeneratedRegex(@"wejd\w+\s+w\s+życie\s+z\s+dn(?:iem)?\.?\s*(?<d>\d{1,2})\.(?<m>\d{1,2})\.(?<y>\d{4})")]
    private static partial Regex NoteDate();

    [GeneratedRegex(@"(\d{1,4}[a-z]{0,4})\[(\d{1,2}[a-z]{0,2})\]")]
    private static partial Regex BracketSuperscript();

    [GeneratedRegex(@"\[([^\[\]]*)\]")]
    private static partial Regex OldWords();

    [GeneratedRegex(@"<([^<>]*)>")]
    private static partial Regex NewWords();

    [GeneratedRegex(@"^\s*Art\.\s1\.\s")]
    private static partial Regex FirstArticle();

    /// <summary><c>Art. 30c. 1. Podatek …</c></summary>
    [GeneratedRegex(@"^\s*Art\.\s(?<n>\d{1,4}[a-z]{0,4})\.\s*(?<rest>.*)$")]
    private static partial Regex ArticleStart();

    /// <summary><c>1a. Podatnik …</c> or <c>5. (uchylony)</c></summary>
    [GeneratedRegex(@"^(?<n>\d{1,3}[a-z]{0,4})\.\s+(?<rest>\S.*)$")]
    private static partial Regex UstepStart();

    [GeneratedRegex(@"^\s*\d{1,3}\)\s+(?:Zmiany tekstu jednolitego|Zmiany wymienionej ustawy|Ustawa utraciła moc|Niniejsza ustawa)")]
    private static partial Regex Footnote();

    [GeneratedRegex(@"\bnie(?=(?:niższ|wyższ|późn|wcześn|więcej|krótsz|dłuższ|większ|mniejsz)\p{Ll}*)")]
    private static partial Regex GluedNie();

    [GeneratedRegex(@"[.;:)]$")]
    private static partial Regex SentenceEnd();

    /// <summary>A line that ends in "ust." or "art." goes on with the number: "w ust.\n2. …" is not ust. 2.</summary>
    [GeneratedRegex(@"(?:^|\s)(?:art|ust|pkt|poz|lit|nr|Nr|zm|r|Dz\.\s?U|t\.\s?j|§)\.?$")]
    private static partial Regex AbbreviationEnd();

    /// <summary>How an ustęp's text begins: a capital letter or "(uchylony)".</summary>
    [GeneratedRegex(@"^(?:\p{Lu}|\()")]
    private static partial Regex ProvisionStart();

    [GeneratedRegex(@"^\s*Art\.\s\d{1,4}[a-z]{0,4}\s*[–-]\s*\d{1,4}[a-z]{0,4}\.")]
    private static partial Regex ArticleRange();

    [GeneratedRegex(@"^(?<level>DZIAŁ|Rozdział|Oddział)\s+[\p{L}\d]+$")]
    private static partial Regex HeadingPattern();

    /// <summary>A line that starts an item of a list: <c>1)</c>, <c>2a)</c>, <c>b)</c>, or a dash.</summary>
    [GeneratedRegex(@"^(?:\d{1,3}[a-z]{0,4}\)|[a-z]{1,3}\)|–)\s")]
    private static partial Regex ListItem();

    /// <summary>A superscript reference left in caret form ("art. 302^1"), shown as people write it.</summary>
    [GeneratedRegex(@"(\d{1,4}[a-z]{0,4})\^(\d{1,2}[a-z]{0,2})")]
    private static partial Regex CaretSuperscript();

    private sealed class Builder
    {
        private readonly List<Article> _articles = [];
        private readonly string?[] _headings = new string?[3];
        private int _headingLevel = -1;
        private bool _headingHasTitle;

        private UnitNumber? _article;
        private readonly List<Paragraph> _paragraphs = [];
        private string _lead = "";
        private UnitNumber? _paragraph;
        private readonly StringBuilder _text = new();
        private string[] _articleHeadings = [];

        public bool AcceptsArticle(UnitNumber number)
        {
            var last = _article ?? (_articles.Count > 0 ? _articles[^1].Number : null);
            return last is null ? number.Main == 1 : number.CompareTo(last.Value) > 0 && number.Main - last.Value.Main <= 40;
        }

        public bool AcceptsParagraph(UnitNumber number)
        {
            if (_article is null) return false;
            var last = _paragraph ?? (_paragraphs.Count > 0 ? _paragraphs[^1].Number : null);
            // Ustępy go up in small steps (1, 1a, 2, 2a, 3); a number further on is a wrapped line, not a new ustęp.
            return last is null ? number.Main <= 1 : number.CompareTo(last.Value) > 0 && number.Main - last.Value.Main <= 2;
        }

        /// <summary>The number right after the last ustęp: 1 → 1a or 2, 1a → 1b or 2.</summary>
        public bool IsNextParagraph(UnitNumber number)
        {
            if (_article is null || number.Sup is not null) return false;
            var last = _paragraph ?? (_paragraphs.Count > 0 ? _paragraphs[^1].Number : null);
            if (last is not { } l) return number.Main == 1 && number.Letters is null;
            if (number.Main == l.Main + 1) return number.Letters is null;
            if (number.Main != l.Main || l.Sup is not null || number.Letters is not { Length: > 0 } letters) return false;
            var expected = l.Letters is null ? "a" : l.Letters[..^1] + (char)(l.Letters[^1] + 1);
            return letters == expected;
        }

        public void Blank()
        {
            if (_headingLevel >= 0 && _headingHasTitle) _headingLevel = -1;
        }

        public void StartHeading(string label)
        {
            FlushArticle();
            var index = label.StartsWith("DZIAŁ", StringComparison.Ordinal) ? 0 : label.StartsWith("Rozdział", StringComparison.Ordinal) ? 1 : 2;
            _headings[index] = label;
            for (var i = index + 1; i < _headings.Length; i++) _headings[i] = null;
            _headingLevel = index;
            _headingHasTitle = false;
        }

        public void SkipRange()
        {
            FlushArticle();
            _headingLevel = -1;
        }

        public void StartArticle(UnitNumber number)
        {
            FlushArticle();
            _headingLevel = -1;
            _article = number;
            _articleHeadings = _headings.Where(h => h is not null).Select(h => h!).ToArray();
        }

        public void StartParagraph(UnitNumber number)
        {
            FlushParagraph();
            _paragraph = number;
        }

        public void Text(string line)
        {
            if (line.Length == 0) return;
            if (_headingLevel >= 0)
            {
                var label = _headings[_headingLevel]!;
                _headings[_headingLevel] = _headingHasTitle ? DziennikUstawText.JoinLine(label, line) : $"{label} – {line}";
                _headingHasTitle = true;
                return;
            }
            if (_article is null) return;
            if (_text.Length > 0 && ListItem().IsMatch(line))
            {
                _text.Append('\n').Append(line);
                return;
            }
            var s = _text.ToString();
            var nl = s.LastIndexOf('\n');
            var last = nl < 0 ? s : s[(nl + 1)..];
            _text.Clear();
            if (nl >= 0) _text.Append(s, 0, nl + 1);
            _text.Append(DziennikUstawText.JoinLine(last, line));
        }

        private string TakeText()
        {
            var text = _text.ToString().Trim();
            _text.Clear();
            text = CaretSuperscript().Replace(text, m =>
                UnitNumber.TryParse($"{m.Groups[1].Value}^{m.Groups[2].Value}", out var n) ? n.ToDisplay() : m.Value);
            return Spaces().Replace(text, " ");
        }

        private void FlushParagraph()
        {
            if (_article is null) return;
            var text = TakeText();
            if (_paragraph is { } number)
            {
                // A removed ustęp ("[2. …]" in force) leaves nothing: it is gone, not repealed.
                if (text.Length > 0) _paragraphs.Add(new Paragraph(number, text, IsRepealed(text), Until(SpentFrom(text))));
            }
            else
            {
                _lead = text;
            }
            _paragraph = null;
        }

        private void FlushArticle()
        {
            if (_article is not { } number) return;
            FlushParagraph();
            var repealed = _paragraphs.Count == 0 && IsRepealed(_lead);
            // An article for a closed period stops applying after it: by its opening words, or when every ustęp has.
            var live = _paragraphs.Where(p => !p.Repealed).ToList();
            var spent = _paragraphs.Count == 0 ? SpentFrom(_lead)
                : live.Count > 0 && live.All(p => p.Validity.Until is not null) ? live.Max(p => p.Validity.Until) : null;
            _articles.Add(new Article(number, _lead, _paragraphs.ToList(), _articleHeadings, repealed, Until(spent), Ustepy: true));
            _article = null;
            _paragraphs.Clear();
            _lead = "";
        }

        private static bool IsRepealed(string text) =>
            text is "(uchylony)" or "(uchylona)" or "(uchylone)" or "(utracił moc)" or "(utraciła moc)" or "(utraciły moc)" or "(pominięty)" or "(pominięta)";

        public IReadOnlyList<Article> Finish()
        {
            FlushArticle();
            return _articles;
        }
    }

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex Spaces();
}
