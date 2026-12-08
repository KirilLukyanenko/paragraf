using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Paragraf.Cli;
using Paragraf.Cli.Evals;
using Paragraf.Rag;

Console.OutputEncoding = Encoding.UTF8;

string? ArgValue(string name)
{
    var at = Array.IndexOf(args, name);
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = [],
    EnvironmentName = Environments.Development, // reads user secrets
});
builder.Logging.SetMinimumLevel(LogLevel.Warning);
// --corpus picks the law before the services are built: the Labour Code (default) or the tax acts.
var corpus = ArgValue("--corpus");
if (corpus is not null) builder.Configuration["Paragraf:Corpus"] = corpus;
builder.Services.AddParagraf(builder.Configuration);
// --host claude-code: every model call goes through `claude -p` on the owner's subscription, not the API. Eval CLI only.
var modelHost = ArgValue("--host") ?? "api";
if (modelHost == "claude-code")
{
    var scratch = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "paragraf-claude-code")).FullName;
    builder.Services.AddSingleton<IChatClient>(new ClaudeCodeChatClient(scratch));
}
else if (modelHost != "api")
{
    throw new ArgumentException($"unknown --host {modelHost}: api or claude-code");
}
// --rewrite-cache file (eval): the rewriter's answers come from a file, so retrieval runs compare on the same queries.
if (ArgValue("--rewrite-cache") is { } rewriteCache)
{
    var registered = builder.Services.Last(d => d.ServiceType == typeof(IChatClient));
    builder.Services.Remove(registered);
    builder.Services.AddSingleton<IChatClient>(sp =>
    {
        var inner = registered.ImplementationInstance as IChatClient ?? (IChatClient)registered.ImplementationFactory!(sp);
        return new RewriteCache(inner, Path.GetFullPath(rewriteCache), sp.GetRequiredService<ParagrafSettings>().RewriteModel);
    });
}
builder.Services.AddSingleton<EvalRunner>();
using var host = builder.Build();
var services = host.Services;
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

var command = args.FirstOrDefault() ?? "help";
var options = Options.Parse(args.Skip(1).ToArray());

switch (command)
{
    case "show":
    {
        // Articles as the library reads them on a date: "paragraf show pit:30c vat:113#1 --corpus tax" (#n: one ustęp).
        var library = services.GetRequiredService<LawLibrary>();
        var date = options.AsOfGiven ? options.AsOf : library.IsMultiAct ? Paragraf.Core.Law.TaxActs.AsOf : options.AsOf;
        foreach (var name in options.Positional)
        {
            var parts = name.Split('#', 2);
            var article = library.Find(parts[0], date);
            var paragraph = article is null || parts.Length == 1 ? null
                : article.Paragraphs.FirstOrDefault(p => p.Number.ToString() == Paragraf.Core.Law.UnitNumber.Parse(parts[1]).ToString());
            Console.WriteLine(article is null ? $"== {name}: not found on {date:yyyy-MM-dd}"
                : parts.Length == 1 ? $"== {name} ({string.Join(" › ", article.Headings)})\n{article.Render(date)}\n"
                : paragraph is null ? $"== {name}: no such ustęp; there are {string.Join(", ", article.Paragraphs.Select(p => p.Number.ToString()))}\n"
                : $"== {name}\n{paragraph.Text}\n");
        }
        return 0;
    }
    case "ingest":
    {
        var result = await services.GetRequiredService<Ingestion>().RunAsync(Console.WriteLine, cts.Token);
        Console.WriteLine($"{result.Chunks} chunks, {result.Tokens} tokens embedded, ${result.CostUsd:0.0000}");
        return 0;
    }
    case "ask":
    {
        var question = options.Positional.FirstOrDefault() ?? throw new ArgumentException("ask \"question\" [--as-of yyyy-MM-dd]");
        var engine = services.GetRequiredService<ParagrafEngine>();
        var settings = options.Apply(engine.Defaults);
        var answer = await engine.AskAsync(question, options.AsOf, settings, cts.Token);
        Console.WriteLine($"[{answer.Status}] as of {answer.AsOf:yyyy-MM-dd}");
        Console.WriteLine(answer.Text);
        Console.WriteLine();
        foreach (var c in answer.Citations)
        {
            Console.WriteLine($"  {(c.Verified ? "OK" : "!! " + c.Problem)} {c.Display ?? c.Citation.Article}: „{c.Citation.Quote}”");
        }
        foreach (var call in answer.ToolCalls)
        {
            Console.WriteLine($"  tool {call.Name}{(call.Failed ? " FAILED" : "")} #{call.Iteration} {call.CallId} {call.Arguments.GetRawText()}");
        }
        foreach (var a in answer.Amounts)
        {
            Console.WriteLine($"  {(a.Verified ? "OK" : "!! not from a tool or the question")} amount {a.Text}");
        }
        Console.WriteLine();
        Console.WriteLine($"sources: {string.Join(", ", answer.Retrieval.Articles.Select(a => "art. " + a.QualifiedKey))}");
        if (answer.Retrieval.Rewrite is { } rw) Console.WriteLine($"search query: {rw.PolishQuery} [{string.Join(", ", rw.Keywords)}]");
        var cost = answer.CostUsd + Pricing.Cost(settings.RewriteModel, answer.Retrieval.RewriteUsage);
        Console.WriteLine($"retrieval {answer.Retrieval.Elapsed.TotalSeconds:0.0}s, answer {answer.GenerationTime.TotalSeconds:0.0}s, " +
                          $"{answer.Usage?.InputTokenCount} in / {answer.Usage?.OutputTokenCount} out tokens, ${cost:0.0000}");
        return 0;
    }
    case "eval":
    {
        var data = LawLibrary.FindDataDirectory(AppContext.BaseDirectory, Environment.CurrentDirectory);
        var repo = Directory.GetParent(data)!.FullName;
        IReadOnlyList<EvalQuestion> questions = EvalQuestion.Load(Path.Combine(repo, "evals", (options.Set ?? "questions") + ".jsonl"));
        if (options.Ids.Count > 0) questions = questions.Where(q => options.Ids.Contains(q.Id)).ToList();
        if (options.Categories.Count > 0) questions = questions.Where(q => options.Categories.Contains(q.Category)).ToList();
        if (options.Sample is { } n)
        {
            // An even spread over the file, which is ordered by category.
            var step = Math.Max(1, questions.Count / n);
            questions = questions.Where((_, i) => i % step == 0).Take(n).ToList();
        }

        var engine = services.GetRequiredService<ParagrafEngine>();
        var multiAct = services.GetRequiredService<LawLibrary>().IsMultiAct;
        var evalOptions = new EvalOptions
        {
            Name = options.Name ?? $"{DateTime.UtcNow:yyyyMMdd-HHmm}",
            Settings = options.Apply(engine.Defaults),
            RetrievalOnly = options.RetrievalOnly,
            Baseline = options.Baseline,
            JudgeModel = options.JudgeModel ?? "claude-sonnet-5-5",
            Parallelism = options.Parallelism ?? 4,
            // The tax set was written against the acts as they read on TaxActs.AsOf.
            AsOf = options.AsOfGiven ? options.AsOf : multiAct ? Paragraf.Core.Law.TaxActs.AsOf : new DateOnly(2026, 11, 23),
            Host = modelHost,
        };
        Console.WriteLine($"{questions.Count} questions: {EvalRunner.Describe(evalOptions)}");
        var (summary, results) = await services.GetRequiredService<EvalRunner>().RunAsync(questions, evalOptions, Console.WriteLine, cts.Token);
        await EvalRunner.WriteAsync(multiAct ? Path.Combine(repo, "evals", "runs", "tax") : Path.Combine(repo, "evals", "runs"), summary, results);
        Console.WriteLine();
        Console.WriteLine(EvalRunner.Markdown(summary, results).Split("## Misses")[0]);
        Console.WriteLine($"written to evals/runs/{(multiAct ? "tax/" : "")}{summary.Name}.json and .md");

        // Quality gates for CI: a run below a threshold fails the build.
        var failures = new List<string>();
        void Gate(string metric, double? value, double? min)
        {
            if (min is { } m && (value ?? 0) < m) failures.Add($"{metric} {value:0.000} < {m:0.000}");
        }
        Gate("retrieval recall", summary.RetrievalRecall, options.MinRecall);
        Gate("status accuracy", summary.StatusAccuracy, options.MinStatus);
        Gate("grounded rate", summary.GroundedRate, options.MinGrounded);
        if (summary.Errors > 0 && options.MinRecall is not null) failures.Add($"{summary.Errors} questions failed with an error");
        foreach (var f in failures) Console.Error.WriteLine($"GATE FAILED: {f}");
        return failures.Count == 0 ? 0 : 2;
    }
    case "seed-payroll":
    {
        // Creates a tenant in comp-ledger and uploads the demo employees, for the payroll tools and their eval.
        var url = new Uri(options.Positional.FirstOrDefault() ?? "http://127.0.0.1:8090");
        var data = LawLibrary.FindDataDirectory(AppContext.BaseDirectory, Environment.CurrentDirectory);
        var csv = await File.ReadAllTextAsync(Path.Combine(Directory.GetParent(data)!.FullName, "evals", "payroll", "employees.csv"), cts.Token);
        var tenant = await PayrollSeed.SeedAsync(url, csv, cts.Token);
        Console.WriteLine($"tenant {tenant}; set CompLedger__Endpoint={new Uri(url, "/mcp")} and CompLedger__TenantId={tenant}");
        return 0;
    }
    case "eval-payroll":
    {
        var engine = services.GetRequiredService<ParagrafEngine>();
        if (!engine.HasPayroll) throw new InvalidOperationException("Set CompLedger:Endpoint and CompLedger:TenantId (see seed-payroll).");
        var data = LawLibrary.FindDataDirectory(AppContext.BaseDirectory, Environment.CurrentDirectory);
        var repo = Directory.GetParent(data)!.FullName;
        IReadOnlyList<PayrollQuestion> questions = PayrollQuestion.Load(Path.Combine(repo, "evals", "payroll", "questions.jsonl"));
        if (options.Ids.Count > 0) questions = questions.Where(q => options.Ids.Contains(q.Id)).ToList();
        var settings = options.Apply(engine.Defaults);
        var name = "payroll-" + (options.Name ?? $"{DateTime.UtcNow:yyyyMMdd-HHmm}");
        Console.WriteLine($"{questions.Count} payroll questions, {settings.Answer.Model}");
        // The law as of the date the eval set was written: amounts and dates in it are fixed.
        var asOf = options.AsOfGiven ? options.AsOf : new DateOnly(2026, 11, 23);
        var (summary, results) = await PayrollEval.RunAsync(engine, questions, settings, asOf, name, options.Parallelism ?? 4, Console.WriteLine, cts.Token);
        await PayrollEval.WriteAsync(Path.Combine(repo, "evals", "runs"), summary, results);
        Console.WriteLine();
        Console.WriteLine(PayrollEval.Markdown(summary, results).Split("## Answers")[0]);
        Console.WriteLine($"written to evals/runs/{name}.json and .md");
        return options.MinCorrect is { } min && summary.Correct < min ? 2 : 0;
    }
    case "asks":
    {
        // The API's ask log: from ConnectionStrings:Paragraf, or from a file exported from the server.
        var since = DateTimeOffset.UtcNow.AddDays(-(options.Days ?? 30));
        IReadOnlyList<AskLog.Entry> asks;
        if (options.File is { } file)
        {
            asks = AskReport.Load(file).Where(a => a.At > since).ToList();
        }
        else
        {
            var log = services.GetRequiredService<AskLog>();
            await log.EnsureSchemaAsync(cts.Token);
            asks = await log.SinceAsync(since, cts.Token);
        }
        Console.WriteLine(AskReport.Summary(asks));
        if (options.Export is { } export)
        {
            var lines = AskReport.Candidates(asks).ToList();
            await File.WriteAllLinesAsync(export, lines, cts.Token);
            Console.WriteLine($"{lines.Count} misses written to {export} as unlabelled eval questions");
        }
        return 0;
    }
    default:
        Console.WriteLine("""
            paragraf show pit:30c [key…]          print articles as parsed (with --corpus tax)
            paragraf ingest                         embed the Labour Code and load it into PostgreSQL
            paragraf ask "question" [options]       answer one question
            paragraf eval [options]                 run the eval set (evals/questions.jsonl)
            paragraf seed-payroll [comp-ledger url] create a comp-ledger tenant with the demo employees
            paragraf eval-payroll [options]         run the calculation eval set (evals/payroll/questions.jsonl)
            paragraf asks [--days N] [--file F] [--export F]
                                                    what the demo was asked; the misses as unlabelled eval questions

            law and models: --corpus labour|tax (default labour)  --host api|claude-code (claude -p on the subscription; eval CLI only)
            options: --as-of yyyy-MM-dd  --model M  --effort low|medium|high  --articles K  --lexical-weight W
                     --no-vector --no-lexical --no-named --no-rewrite --no-parts --no-setters --no-tools
                     eval: --set questions|holdout|tax --retrieval-only --rewrite-cache FILE --baseline (a plain chat, no articles) --name N --sample N --ids q001,q002 --category lookup --judge M --parallel N
                           gates (exit 2 below): --min-recall F --min-status F --min-grounded F; eval-payroll: --min-correct F
            """);
        return command == "help" ? 0 : 1;
}

internal sealed class Options
{
    public List<string> Positional { get; } = [];
    public DateOnly AsOf { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    public bool AsOfGiven { get; private set; }
    public bool NoTools { get; private set; }
    public string? Set { get; private set; }
    public double? MinCorrect { get; private set; }
    public string? Model { get; private set; }
    public ReasoningEffort? Effort { get; private set; }
    public int? Articles { get; private set; }
    public double? LexicalWeight { get; private set; }
    public bool NoVector { get; private set; }
    public bool NoLexical { get; private set; }
    public bool NoNamed { get; private set; }
    public bool NoRewrite { get; private set; }
    public bool NoParts { get; private set; }
    public bool NoSetters { get; private set; }
    public bool RetrievalOnly { get; private set; }
    public bool Baseline { get; private set; }
    public string? Name { get; private set; }
    public int? Sample { get; private set; }
    public HashSet<string> Ids { get; } = [];
    public HashSet<string> Categories { get; } = [];
    public string? JudgeModel { get; private set; }
    public int? Parallelism { get; private set; }
    public double? MinRecall { get; private set; }
    public double? MinStatus { get; private set; }
    public double? MinGrounded { get; private set; }
    public int? Days { get; private set; }
    public string? File { get; private set; }
    public string? Export { get; private set; }

    private static double Fraction(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    public static Options Parse(string[] args)
    {
        var o = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
            switch (args[i])
            {
                case "--as-of": o.AsOf = DateOnly.Parse(Next()); o.AsOfGiven = true; break;
                case "--no-tools": o.NoTools = true; break;
                case "--set": o.Set = Next(); break;
                case "--min-correct": o.MinCorrect = Fraction(Next()); break;
                case "--model": o.Model = Next(); break;
                case "--effort":
                    o.Effort = Next() switch
                    {
                        "low" => ReasoningEffort.Low,
                        "medium" => ReasoningEffort.Medium,
                        "high" => ReasoningEffort.High,
                        var e => throw new ArgumentException($"unknown effort {e}"),
                    };
                    break;
                case "--articles": o.Articles = int.Parse(Next()); break;
                case "--lexical-weight": o.LexicalWeight = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--no-vector": o.NoVector = true; break;
                case "--no-lexical": o.NoLexical = true; break;
                case "--no-named": o.NoNamed = true; break;
                case "--no-rewrite": o.NoRewrite = true; break;
                case "--no-parts": o.NoParts = true; break;
                case "--no-setters": o.NoSetters = true; break;
                case "--retrieval-only": o.RetrievalOnly = true; break;
                case "--baseline": o.Baseline = true; break;
                case "--name": o.Name = Next(); break;
                case "--sample": o.Sample = int.Parse(Next()); break;
                case "--ids": foreach (var id in Next().Split(',')) o.Ids.Add(id.Trim()); break;
                case "--category": foreach (var c in Next().Split(',')) o.Categories.Add(c.Trim()); break;
                case "--judge": o.JudgeModel = Next(); break;
                case "--parallel": o.Parallelism = int.Parse(Next()); break;
                case "--min-recall": o.MinRecall = Fraction(Next()); break;
                case "--min-status": o.MinStatus = Fraction(Next()); break;
                case "--min-grounded": o.MinGrounded = Fraction(Next()); break;
                case "--days": o.Days = int.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
                case "--file": o.File = Next(); break;
                case "--export": o.Export = Next(); break;
                case "--corpus" or "--host" or "--rewrite-cache": Next(); break; // read before the host is built

                default: o.Positional.Add(args[i]); break;
            }
        }
        return o;
    }

    public ParagrafSettings Apply(ParagrafSettings s) => s with
    {
        Retrieval = s.Retrieval with
        {
            Vector = s.Retrieval.Vector && !NoVector,
            Lexical = s.Retrieval.Lexical && !NoLexical,
            NamedArticles = s.Retrieval.NamedArticles && !NoNamed,
            Rewrite = s.Retrieval.Rewrite && !NoRewrite,
            Parts = s.Retrieval.Parts && !NoParts,
            Setters = s.Retrieval.Setters && !NoSetters,
            Articles = Articles ?? s.Retrieval.Articles,
            LexicalWeight = LexicalWeight ?? s.Retrieval.LexicalWeight,
        },
        Answer = s.Answer with
        {
            Model = Model ?? s.Answer.Model,
            Effort = Effort ?? s.Answer.Effort,
            Tools = s.Answer.Tools && !NoTools,
        },
    };
}
