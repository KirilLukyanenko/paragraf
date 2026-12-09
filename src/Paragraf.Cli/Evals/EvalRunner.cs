using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using Paragraf.Core.Law;
using Paragraf.Rag;

namespace Paragraf.Cli.Evals;

public sealed record EvalOptions
{
    public required string Name { get; init; }
    public required ParagrafSettings Settings { get; init; }
    /// <summary>Only retrieval: no answer and no judge. Costs the rewrite and the embeddings only.</summary>
    public bool RetrievalOnly { get; init; }
    /// <summary>
    /// A plain chat as the baseline: the same model and effort, given only the date, that the user is in Poland, and
    /// the question, with no articles, no tools and no prompt of ours. Retrieval still runs, but only so the judge reads the answer
    /// against the law (the retrieved articles and the expected ones), as it does for paragraf's answers.
    /// </summary>
    public bool Baseline { get; init; }
    public string JudgeModel { get; init; } = "claude-sonnet-5-5";
    public int Parallelism { get; init; } = 4;
    /// <summary>The date the law is read on: fixed, so runs on different days compare.</summary>
    public DateOnly AsOf { get; init; } = new(2026, 11, 23);
    /// <summary>Where the models run: "api" (Anthropic API) or "claude-code" (claude -p on the subscription).</summary>
    public string Host { get; init; } = "api";
}

public sealed record QuestionResult
{
    public required string Id { get; init; }
    public required string Category { get; init; }
    public required string Lang { get; init; }
    public required IReadOnlyList<string> Expected { get; init; }
    public required IReadOnlyList<string> Retrieved { get; init; }
    public double? RetrievalRecall { get; init; }
    /// <summary>Share of the evidence quotes that are in the text the model reads: for a long article, only its parts
    /// that were found go in, so the article can be retrieved and the quote still missing.</summary>
    public double? EvidenceRecall { get; init; }
    public IReadOnlyList<string> EvidenceMissing { get; init; } = [];
    /// <summary>Characters of law the model reads: what the sources add to the prompt.</summary>
    public int SourceChars { get; init; }
    public int? FirstExpectedRank { get; init; }
    public string? Status { get; init; }
    public bool? StatusOk { get; init; }
    public int Citations { get; init; }
    public int VerifiedCitations { get; init; }
    public IReadOnlyList<string> CitationProblems { get; init; } = [];
    public double? CitationRecall { get; init; }
    public bool? Grounded { get; init; }
    public IReadOnlyList<string> ToolsCalled { get; init; } = [];
    /// <summary>The final answer is in the question's language (as code detects it).</summary>
    public bool? LanguageOk { get; init; }
    /// <summary>The first answer was in another language and was written again.</summary>
    public bool LanguageRewritten { get; init; }
    public int? PointsMet { get; init; }
    public int? Points { get; init; }
    public IReadOnlyList<string> ContradictedClaims { get; init; } = [];
    public IReadOnlyList<string> OutsideClaims { get; init; } = [];
    /// <summary>Baseline only: the articles the answer names, and those of them the code doesn't have on the date.</summary>
    public IReadOnlyList<string>? Mentioned { get; init; }
    public IReadOnlyList<string> MentionedMissing { get; init; } = [];
    public string? Answer { get; init; }
    public decimal CostUsd { get; init; }
    public double RetrievalMs { get; init; }
    public double GenerationMs { get; init; }
    public string? Error { get; init; }
}

public sealed record RunSummary
{
    public required string Name { get; init; }
    public required string Configuration { get; init; }
    public required DateTimeOffset At { get; init; }
    public required int Questions { get; init; }
    public double RetrievalRecall { get; init; }
    public double RetrievalAllFound { get; init; }
    public double? EvidenceRecall { get; init; }
    public double SourceCharsMean { get; init; }
    public double Mrr { get; init; }
    public double? StatusAccuracy { get; init; }
    public double? CitationPrecision { get; init; }
    public double? CitationRecall { get; init; }
    public double? GroundedRate { get; init; }
    public double? LanguageRate { get; init; }
    public int LanguageRewrites { get; init; }
    public double? PointsMetRate { get; init; }
    public double? AnswersContradictingSources { get; init; }
    public double? AnswersWithOutsideClaims { get; init; }
    public decimal CostUsd { get; init; }
    public decimal CostPerQuestionUsd { get; init; }
    public double LatencyP50Ms { get; init; }
    public double LatencyP95Ms { get; init; }
    public int Errors { get; init; }
    public bool Baseline { get; init; }
    public double? AnswersNamingMissingArticles { get; init; }
    public IReadOnlyDictionary<string, CategorySummary> ByCategory { get; init; } = new Dictionary<string, CategorySummary>();
}

public sealed record CategorySummary(int Questions, double? RetrievalRecall, double? StatusAccuracy, double? PointsMetRate, double? GroundedRate);

public sealed class EvalRunner(Retriever retriever, Answerer answerer, LawLibrary library, IChatClient chat)
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<(RunSummary Summary, IReadOnlyList<QuestionResult> Results)> RunAsync(
        IReadOnlyList<EvalQuestion> questions, EvalOptions options, Action<string> log, CancellationToken ct)
    {
        var judge = new Judge(chat, options.JudgeModel, library);
        var results = new ConcurrentBag<QuestionResult>();
        var done = 0;
        await Parallel.ForEachAsync(questions, new ParallelOptions { MaxDegreeOfParallelism = options.Parallelism, CancellationToken = ct },
            async (q, token) =>
            {
                var result = await RunOneAsync(q, options, judge, token);
                results.Add(result);
                var n = Interlocked.Increment(ref done);
                log($"[{n}/{questions.Count}] {q.Id} {q.Category,-26} recall={Fmt(result.RetrievalRecall)} status={result.Status ?? "-"}{(result.StatusOk == false ? " (WRONG)" : "")} " +
                    $"cites={result.VerifiedCitations}/{result.Citations} points={result.PointsMet?.ToString() ?? "-"}/{result.Points?.ToString() ?? "-"} ${result.CostUsd:0.0000}{(result.Error is null ? "" : " ERROR " + result.Error)}");
            });
        var ordered = results.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
        return (Summarize(ordered, options), ordered);
    }

    private async Task<QuestionResult> RunOneAsync(EvalQuestion q, EvalOptions options, Judge judge, CancellationToken ct)
    {
        var expected = q.Expected.Select(e => e.Key).Distinct().ToList();
        try
        {
            var retrieval = await retriever.RetrieveAsync(q.Question, options.AsOf, options.Settings.Retrieval, ct);
            var retrieved = retrieval.Articles.Select(a => a.QualifiedKey).ToList();
            double? recall = expected.Count == 0 ? null : expected.Count(retrieved.Contains) / (double)expected.Count;
            var sources = retrieval.Articles.Select(a => a.Render(options.AsOf)).Concat(retrieval.ReferencedPoints).ToList();
            var missingEvidence = expected.Count == 0 ? [] : q.Evidence.Where(e => !sources.Any(t => Paragraf.Core.Answers.CitationCheck.QuoteIsIn(e, t))).ToList();
            int? firstRank = expected.Count == 0 ? null : retrieved.Select((k, i) => (k, i)).Where(x => expected.Contains(x.k)).Select(x => (int?)x.i + 1).FirstOrDefault();
            var cost = Pricing.Cost(options.Settings.RewriteModel, retrieval.RewriteUsage);
            var baseResult = new QuestionResult
            {
                Id = q.Id, Category = q.Category, Lang = q.Lang, Expected = expected, Retrieved = retrieved,
                RetrievalRecall = recall, FirstExpectedRank = firstRank, CostUsd = cost,
                EvidenceRecall = expected.Count == 0 || q.Evidence.Count == 0 ? null : 1.0 - missingEvidence.Count / (double)q.Evidence.Count,
                EvidenceMissing = missingEvidence,
                SourceChars = sources.Sum(s => s.Length),
                RetrievalMs = retrieval.Elapsed.TotalMilliseconds,
            };
            if (options.RetrievalOnly) return baseResult;
            if (options.Baseline) return await RunBaselineAsync(q, options, judge, retrieval, expected, baseResult, ct);

            var tools = options.Settings.Answer.Tools && !library.IsMultiAct ? new Paragraf.Rag.Payroll.LabourTools(library, null, options.AsOf) : null;
            var answer = await answerer.AnswerAsync(q.Question, options.AsOf, retrieval, options.Settings.Answer, tools, ct);
            cost += answer.CostUsd;
            var citedArticles = answer.Citations.Where(c => c.Verified)
                .Select(c => UnitNumber.TryParse(c.Citation.Article, out var n) ? Act.Qualify(library.IsMultiAct ? c.Citation.Act ?? "" : "", n.ToString()) : "").ToHashSet();
            var (verdict, judgeUsage) = q.AnswerPoints.Count == 0 ? (null, null) : await judge.GradeAsync(q, answer, ct);
            cost += Pricing.Cost(judge.Model, judgeUsage);
            return baseResult with
            {
                Status = answer.Status.ToString(),
                StatusOk = q.AcceptableStatuses.Contains(answer.Status),
                Citations = answer.Citations.Count,
                VerifiedCitations = answer.Citations.Count(c => c.Verified),
                CitationProblems = answer.Citations.Where(c => !c.Verified).Select(c => $"{c.Display ?? c.Citation.Article}: {c.Problem}").ToList(),
                CitationRecall = expected.Count == 0 ? null : expected.Count(citedArticles.Contains) / (double)expected.Count,
                Grounded = answer.Grounded,
                ToolsCalled = answer.ToolCalls.Select(c => c.Name).ToList(),
                LanguageOk = answer.Language?.Matches,
                LanguageRewritten = answer.Language?.Rewritten == true,
                PointsMet = verdict?.Points.Count(p => p.Met),
                Points = verdict is null ? null : q.AnswerPoints.Count,
                ContradictedClaims = verdict?.ContradictedClaims ?? [],
                OutsideClaims = verdict?.OutsideClaims ?? [],
                Answer = answer.Text,
                CostUsd = cost,
                GenerationMs = answer.GenerationTime.TotalMilliseconds,
            };
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return new QuestionResult
            {
                Id = q.Id, Category = q.Category, Lang = q.Lang, Expected = expected, Retrieved = [],
                Error = $"{e.GetType().Name}: {e.Message}",
            };
        }
    }

    private async Task<QuestionResult> RunBaselineAsync(EvalQuestion q, EvalOptions options, Judge judge, Retrieval retrieval,
        IReadOnlyList<string> expected, QuestionResult baseResult, CancellationToken ct)
    {
        var settings = options.Settings.Answer;
        var watch = Stopwatch.StartNew();
        // What a chat app gives the model, and what a user would say first: the date and that they are in Poland (an English
        // question about "my notice" is otherwise read as British or American). Nothing about the law.
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, $"Today is {options.AsOf:yyyy-MM-dd}. The user lives and works in Poland."), new ChatMessage(ChatRole.User, q.Question)],
            new ChatOptions { ModelId = settings.Model, MaxOutputTokens = settings.MaxOutputTokens, Reasoning = new ReasoningOptions { Effort = settings.Effort } },
            ct);
        watch.Stop();
        var text = response.Text;
        var cost = baseResult.CostUsd + Pricing.Cost(settings.Model, response.Usage);

        // The judge reads the answer against the articles paragraf retrieved plus the expected ones, so a correct answer
        // from memory is never marked as "outside the sources" for want of the article that supports it.
        var sources = retrieval.Articles.Select(a => (Key: a.QualifiedKey, Text: a.Render(options.AsOf)))
            .Concat(expected.Select(e => (Key: e, Text: library.Find(e, options.AsOf)?.Render(options.AsOf))).Where(x => x.Text is not null).Select(x => (x.Key, Text: x.Text!)))
            .DistinctBy(x => x.Key)
            .Select(x => judge.Source(x.Key, x.Text));
        var (verdict, judgeUsage) = q.AnswerPoints.Count == 0 ? (null, null) : await judge.GradeAsync(q, "plain_chat", text, sources, ct);
        cost += Pricing.Cost(judge.Model, judgeUsage);

        // Which articles the answer names ("art. 129 § 1", "Article 154", "ст. 36"): it has no citations to check.
        // A plain answer about several acts names numbers without a code a program can read: there a mention counts for
        // an expected article when the number matches, and is missing when no act has it.
        var mentioned = Paragraf.Core.Answers.ArticleMentions.Find(text);
        bool Mentions(string key) => mentioned.Contains(library.IsMultiAct ? Act.Split(key).Number : key);
        bool Missing(string m) => library.IsMultiAct
            ? library.FindInAll(UnitNumber.Parse(m), options.AsOf).Count == 0
            : library.Act.Find(UnitNumber.Parse(m), options.AsOf) is null;
        return baseResult with
        {
            Status = "PlainChat",
            CitationRecall = expected.Count == 0 ? null : expected.Count(Mentions) / (double)expected.Count,
            Mentioned = mentioned.Order(StringComparer.Ordinal).ToList(),
            MentionedMissing = mentioned.Where(Missing).Order(StringComparer.Ordinal).ToList(),
            PointsMet = verdict?.Points.Count(p => p.Met),
            Points = verdict is null ? null : q.AnswerPoints.Count,
            ContradictedClaims = verdict?.ContradictedClaims ?? [],
            OutsideClaims = verdict?.OutsideClaims ?? [],
            Answer = text,
            CostUsd = cost,
            GenerationMs = watch.Elapsed.TotalMilliseconds,
        };
    }

    private static RunSummary Summarize(IReadOnlyList<QuestionResult> r, EvalOptions options)
    {
        var ok = r.Where(x => x.Error is null).ToList();
        var answerable = ok.Where(x => x.RetrievalRecall is not null).ToList();
        var answered = ok.Where(x => x.Status is not null).ToList();
        var latencies = ok.Select(x => x.RetrievalMs + x.GenerationMs).Order().ToList();
        var cost = r.Sum(x => x.CostUsd);
        return new RunSummary
        {
            Name = options.Name,
            Configuration = Describe(options),
            At = DateTimeOffset.UtcNow,
            Questions = r.Count,
            RetrievalRecall = Avg(answerable.Select(x => x.RetrievalRecall!.Value)) ?? 0,
            RetrievalAllFound = Avg(answerable.Select(x => x.RetrievalRecall == 1.0 ? 1.0 : 0.0)) ?? 0,
            EvidenceRecall = Avg(answerable.Where(x => x.EvidenceRecall is not null).Select(x => x.EvidenceRecall!.Value)),
            SourceCharsMean = Avg(ok.Select(x => (double)x.SourceChars)) ?? 0,
            Mrr = Avg(answerable.Select(x => x.FirstExpectedRank is { } k ? 1.0 / k : 0.0)) ?? 0,
            Baseline = options.Baseline,
            AnswersNamingMissingArticles = options.Baseline && answered.Count > 0 ? answered.Count(x => x.MentionedMissing.Count > 0) / (double)answered.Count : null,
            // A plain chat has no status and no citations to check: those stay empty for it.
            StatusAccuracy = Avg(answered.Where(x => x.StatusOk is not null).Select(x => x.StatusOk == true ? 1.0 : 0.0)),
            CitationPrecision = answered.Sum(x => x.Citations) == 0 ? null : answered.Sum(x => x.VerifiedCitations) / (double)answered.Sum(x => x.Citations),
            CitationRecall = Avg(answered.Where(x => x.CitationRecall is not null).Select(x => x.CitationRecall!.Value)),
            GroundedRate = Avg(answered.Where(x => x.Grounded is not null).Select(x => x.Grounded == true ? 1.0 : 0.0)),
            LanguageRate = Avg(answered.Where(x => x.LanguageOk is not null).Select(x => x.LanguageOk == true ? 1.0 : 0.0)),
            LanguageRewrites = answered.Count(x => x.LanguageRewritten),
            PointsMetRate = answered.Sum(x => x.Points ?? 0) == 0 ? null : answered.Sum(x => x.PointsMet ?? 0) / (double)answered.Sum(x => x.Points ?? 0),
            AnswersContradictingSources = answered.Count == 0 ? null : answered.Count(x => x.ContradictedClaims.Count > 0) / (double)answered.Count,
            AnswersWithOutsideClaims = answered.Count == 0 ? null : answered.Count(x => x.OutsideClaims.Count > 0) / (double)answered.Count,
            CostUsd = Math.Round(cost, 4),
            CostPerQuestionUsd = r.Count == 0 ? 0 : Math.Round(cost / r.Count, 4),
            LatencyP50Ms = Percentile(latencies, 0.5),
            LatencyP95Ms = Percentile(latencies, 0.95),
            Errors = r.Count - ok.Count,
            ByCategory = ok.GroupBy(x => x.Category).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => new CategorySummary(
                g.Count(),
                Avg(g.Where(x => x.RetrievalRecall is not null).Select(x => x.RetrievalRecall!.Value)),
                Avg(g.Where(x => x.StatusOk is not null).Select(x => x.StatusOk == true ? 1.0 : 0.0)),
                g.Sum(x => x.Points ?? 0) == 0 ? null : g.Sum(x => x.PointsMet ?? 0) / (double)g.Sum(x => x.Points ?? 0),
                Avg(g.Where(x => x.Grounded is not null).Select(x => x.Grounded == true ? 1.0 : 0.0)))),
        };
    }

    public static string Describe(EvalOptions o) => (o.Host == "api" ? "" : $"[models via {o.Host}; cost is the API-equivalent price] ") + (o.Baseline
        ? $"plain chat (baseline): {o.Settings.Answer.Model} effort {o.Settings.Answer.Effort}, given only the date, that the user is in Poland, and the question, " +
          $"no articles, no tools; judge {o.JudgeModel} reads the answer against the retrieved and the expected articles"
        : o.RetrievalOnly
        ? $"retrieval {o.Settings.Retrieval.Describe()}, rewrite {o.Settings.RewriteModel}, embeddings {o.Settings.EmbeddingModel}"
        : $"retrieval {o.Settings.Retrieval.Describe()}, answer {o.Settings.Answer.Model} effort {o.Settings.Answer.Effort}{(o.Settings.Answer.Tools ? " with tools" : "")}, judge {o.JudgeModel}");

    private static double? Avg(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : list.Average();
    }

    private static double Percentile(IReadOnlyList<double> sorted, double p) =>
        sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)Math.Ceiling(p * sorted.Count) - 1)];

    private static string Fmt(double? v) => v is null ? "-" : v.Value.ToString("0.00");

    public static async Task WriteAsync(string directory, RunSummary summary, IReadOnlyList<QuestionResult> results)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{summary.Name}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new { summary, results }, Json));
        await File.WriteAllTextAsync(Path.Combine(directory, $"{summary.Name}.md"), Markdown(summary, results));
    }

    public static string Markdown(RunSummary s, IReadOnlyList<QuestionResult> results)
    {
        static string P(double? v) => v is null ? "–" : $"{v.Value * 100:0.0}%";
        var sb = new StringBuilder();
        sb.AppendLine($"# Eval run `{s.Name}`").AppendLine();
        sb.AppendLine($"{s.Configuration}. {s.Questions} questions, {s.At:yyyy-MM-dd HH:mm} UTC.").AppendLine();
        sb.AppendLine("| Metric | Value |").AppendLine("|---|---|");
        sb.AppendLine($"| Retrieval recall (expected articles among those given to the model) | {P(s.RetrievalRecall)} |");
        sb.AppendLine($"| All expected articles retrieved | {P(s.RetrievalAllFound)} |");
        if (s.EvidenceRecall is not null) sb.AppendLine($"| Evidence quotes in the text the model reads | {P(s.EvidenceRecall)} |");
        if (s.SourceCharsMean > 0) sb.AppendLine($"| Characters of law in the prompt (mean) | {s.SourceCharsMean:N0} |");
        sb.AppendLine($"| MRR of the first expected article | {s.Mrr:0.000} |");
        if (s.Baseline)
        {
            sb.AppendLine($"| Expected articles named in the answer (no citations to verify) | {P(s.CitationRecall)} |");
            sb.AppendLine($"| Answers naming an article the code doesn't have on the date | {P(s.AnswersNamingMissingArticles)} |");
            sb.AppendLine($"| Expected points made (judge) | {P(s.PointsMetRate)} |");
            sb.AppendLine($"| Answers contradicting the law (judge) | {P(s.AnswersContradictingSources)} |");
            sb.AppendLine($"| Answers adding law from outside the articles (judge) | {P(s.AnswersWithOutsideClaims)} |");
        }
        else if (s.StatusAccuracy is not null)
        {
            sb.AppendLine($"| Status correct (answers / says not in the code / out of scope) | {P(s.StatusAccuracy)} |");
            sb.AppendLine($"| Citation precision (citations verified by code) | {P(s.CitationPrecision)} |");
            sb.AppendLine($"| Citation recall (expected articles cited and verified) | {P(s.CitationRecall)} |");
            sb.AppendLine($"| Grounded answers (every citation verified, at least one) | {P(s.GroundedRate)} |");
            if (s.LanguageRate is not null)
            {
                sb.AppendLine($"| Answers in the question's language (checked by code) | {P(s.LanguageRate)} ({s.LanguageRewrites} written again) |");
            }
            sb.AppendLine($"| Expected points made (judge) | {P(s.PointsMetRate)} |");
            sb.AppendLine($"| Answers contradicting the sources (judge) | {P(s.AnswersContradictingSources)} |");
            sb.AppendLine($"| Answers adding law from outside the sources (judge) | {P(s.AnswersWithOutsideClaims)} |");
        }
        sb.AppendLine($"| Cost | ${s.CostUsd:0.00} (${s.CostPerQuestionUsd:0.0000} per question) |");
        sb.AppendLine($"| Latency p50 / p95 | {s.LatencyP50Ms / 1000:0.0} s / {s.LatencyP95Ms / 1000:0.0} s |");
        sb.AppendLine($"| Errors | {s.Errors} |").AppendLine();
        sb.AppendLine("| Category | n | Retrieval recall | Status | Points | Grounded |").AppendLine("|---|---|---|---|---|---|");
        foreach (var (category, c) in s.ByCategory)
        {
            sb.AppendLine($"| {category} | {c.Questions} | {P(c.RetrievalRecall)} | {P(c.StatusAccuracy)} | {P(c.PointsMetRate)} | {P(c.GroundedRate)} |");
        }
        // A baseline's misses are about its answer: retrieval there only picks what the judge reads.
        var misses = s.Baseline
            ? results.Where(r => r.PointsMet < r.Points || r.MentionedMissing.Count > 0 || r.ContradictedClaims.Count > 0 || r.OutsideClaims.Count > 0 || r.Error is not null).ToList()
            : results.Where(r => r.RetrievalRecall is < 1.0 || r.EvidenceRecall is < 1.0 || r.StatusOk == false || r.Grounded == false || r.ContradictedClaims.Count > 0 || r.OutsideClaims.Count > 0 || r.Error is not null).ToList();
        if (misses.Count > 0)
        {
            sb.AppendLine().AppendLine("## Misses").AppendLine();
            foreach (var r in misses)
            {
                var why = new List<string>();
                if (r.Error is not null) why.Add($"error: {r.Error}");
                if (s.Baseline && r.PointsMet < r.Points) why.Add($"points {r.PointsMet}/{r.Points}");
                if (r.MentionedMissing.Count > 0) why.Add($"names articles the code doesn't have: {string.Join(", ", r.MentionedMissing)}");
                if (!s.Baseline && r.RetrievalRecall is < 1.0) why.Add($"retrieved {string.Join(", ", r.Retrieved)}; expected {string.Join(", ", r.Expected)}");
                if (!s.Baseline && r.EvidenceMissing.Count > 0) why.Add($"evidence not in the sources: {string.Join(" | ", r.EvidenceMissing.Select(e => $"„{e}”"))}");
                if (r.StatusOk == false) why.Add($"status {r.Status}");
                if (r.Grounded == false) why.Add($"citations: {string.Join("; ", r.CitationProblems.DefaultIfEmpty("none given"))}");
                if (r.ContradictedClaims.Count > 0) why.Add($"CONTRADICTS: {string.Join(" | ", r.ContradictedClaims)}");
                if (r.OutsideClaims.Count > 0) why.Add($"outside: {string.Join(" | ", r.OutsideClaims)}");
                sb.AppendLine($"- **{r.Id}** ({r.Category}, {r.Lang}): {string.Join(". ", why)}");
            }
        }
        return sb.ToString();
    }
}
