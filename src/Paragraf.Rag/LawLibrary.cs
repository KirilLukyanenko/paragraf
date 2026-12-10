using Paragraf.Core.Law;
using Paragraf.Core.Search;

namespace Paragraf.Rag;

/// <summary>
/// The acts in memory: parsed once at start from the texts in the repository. Articles for the prompt and for
/// citation checks come from here; the database only answers "which chunks". One act (the Labour Code) keeps bare keys;
/// several (the tax acts) key their articles with the act's code: <c>pit:30c</c>.
/// </summary>
public sealed class LawLibrary
{
    /// <summary>The acts, the main one first.</summary>
    public IReadOnlyList<Act> Acts { get; }

    /// <summary>The main act: the only one for the Labour Code.</summary>
    public Act Act => Acts[0];

    /// <summary>What the chunk store files this library's chunks under: the act's ELI, or a corpus name.</summary>
    public string CorpusId { get; }

    /// <summary>How the prompts name the law.</summary>
    public LawDomain Domain { get; }

    public IReadOnlyList<Chunk> Chunks { get; }
    private readonly Dictionary<string, Chunk> _byId;
    private readonly Dictionary<string, int> _order;
    private readonly Dictionary<string, Act> _byCode;

    public LawLibrary(Act act) : this([act], act.Eli, LawDomain.LabourCode) { }

    public LawLibrary(IReadOnlyList<Act> acts, string corpusId, LawDomain domain)
    {
        Acts = acts;
        CorpusId = corpusId;
        Domain = domain;
        _byCode = acts.ToDictionary(a => a.Code);
        Chunks = acts.SelectMany(Chunker.Chunk).ToList();
        _byId = Chunks.ToDictionary(c => c.Id);
        _order = Chunks.Select((c, i) => (c.Id, i)).ToDictionary(x => x.Id, x => x.i);
        Bm25 = new Bm25Index(Chunks.Select(c => (c.Id, c.Content)));
        _setters = acts.SelectMany(a => ValueSetters.Index(a).Select(e => (Key: Act.Qualify(a.Code, e.Key.ToString()), Setters: e.Value.Select(s => Act.Qualify(a.Code, s.ToString())).ToList())))
            .ToDictionary(e => e.Key, e => (IReadOnlyList<string>)e.Setters);
    }

    private readonly Dictionary<string, IReadOnlyList<string>> _setters;

    /// <summary>
    /// Provisions in force on the date that set a rate or an amount the article defines (<see cref="ValueSetters"/>),
    /// the newest first: art. 41 of the VAT act says 22 %, art. 146ef sets 23 %.
    /// </summary>
    public IReadOnlyList<string> SettersOf(string key, DateOnly date) =>
        _setters.GetValueOrDefault(key, [])
            .Select(k => (Key: k, Article: Find(k, date)))
            .Where(s => s.Article is { Repealed: false } a && ValueSetters.MayApply(ValueSetters.TextOf(a), date))
            .OrderByDescending(s => ValueSetters.LatestYear(ValueSetters.TextOf(s.Article!)))
            .Select(s => s.Key)
            .ToList();

    public Bm25Index Bm25 { get; }

    public bool IsMultiAct => Acts.Count > 1;

    public static LawLibrary KodeksPracy(string dataDirectory) => new(LawParser.Parse(
        File.ReadAllText(Path.Combine(dataDirectory, "kodeks-pracy", "DU-2026-1245.txt")),
        eli: "DU/2026/1245",
        title: "Kodeks pracy",
        stateOfLaw: new DateOnly(2026, 8, 27)));

    /// <summary>The tax and social insurance acts of a sole trader and Prawo przedsiębiorców, read on <see cref="TaxActs.AsOf"/>.</summary>
    public static LawLibrary Tax(string dataDirectory) => new(
        TaxActs.Load(dataDirectory, TaxActs.AsOf).Select(r => r.Act).ToList(),
        $"tax/{TaxActs.AsOf:yyyy-MM-dd}",
        LawDomain.Tax);

    public Chunk? Chunk(string id) => _byId.GetValueOrDefault(id);

    /// <summary>Position of a chunk in text order, to show the fragments of a long article in the act's own order.</summary>
    public int OrderOf(string chunkId) => _order.GetValueOrDefault(chunkId, int.MaxValue);

    public Act? ActByCode(string code) => _byCode.GetValueOrDefault(code);

    /// <summary>An article by its key (<c>151^1</c> or <c>pit:30c</c>) as it reads on a date.</summary>
    public Article? Find(string key, DateOnly date)
    {
        var (code, number) = Act.Split(key);
        return ActByCode(code) is { } act && UnitNumber.TryParse(number, out var n) ? act.Find(n, date) : null;
    }

    /// <summary>The acts that have an article with this number on the date: a bare "art. 113" may be in several.</summary>
    public IReadOnlyList<(Act Act, Article Article)> FindInAll(UnitNumber number, DateOnly date) =>
        Acts.Select(a => (Act: a, Article: a.Find(number, date))).Where(x => x.Article is not null)
            .Select(x => (x.Act, x.Article!)).ToList();

    /// <summary>Finds the data directory by walking up from a start folder (the app's or the current one).</summary>
    public static string FindDataDirectory(params string[] starts)
    {
        foreach (var start in starts)
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "data");
                if (File.Exists(Path.Combine(candidate, "kodeks-pracy", "DU-2026-1245.txt"))) return candidate;
            }
        }
        throw new DirectoryNotFoundException("data/kodeks-pracy/DU-2026-1245.txt not found; set Paragraf:DataDirectory.");
    }
}

/// <summary>
/// The law a library holds, as the prompts name it: the query rewriter's corpus and the judge's subject. The Labour
/// Code's wording is the one paragraf was measured with and stays word for word.
/// </summary>
public sealed record LawDomain(string Name, string RewriteArticleHint)
{
    public static readonly LawDomain LabourCode = new(
        "the Polish Labour Code (Kodeks pracy)",
        "Article numbers of the Kodeks pracy the user explicitly names, like \"151^1\"; empty if none are named.");

    public static readonly LawDomain Tax = new(
        "Polish tax and social insurance law for individuals and sole traders: the PIT act (podatek dochodowy od osób " +
        "fizycznych), the lump-sum tax act (ryczałt), the VAT act, the social insurance act (ZUS), the health care " +
        "benefits act (składka zdrowotna) and Prawo przedsiębiorców (starting, suspending and resuming a business)",
        "Articles the user explicitly names, with the act's code when the act is clear (pit, ryczalt, vat, sus, zdrow, pp), " +
        "like \"pit:30c\", or the bare number like \"113\"; empty if none are named.");
}
