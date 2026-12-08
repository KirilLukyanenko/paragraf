using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Paragraf.Cli;

/// <summary>
/// An <see cref="IChatClient"/> for the eval CLI that runs each request through the unmodified Claude Code binary,
/// <c>claude -p</c>, so the owner's Claude subscription pays instead of the API (README, "Runs on the subscription").
/// One process per request: no built-in tools, no MCP servers, no settings or CLAUDE.md, no saved session. The system
/// prompt goes in <c>--system-prompt</c>, the conversation on stdin (prompts with sources pass the Windows limit on a
/// command line), a structured output's schema in <c>--json-schema</c>.
/// Never used by the API server: a service that answers others through a subscription sign-in would relay it, which
/// Anthropic's terms reserve for ordinary use of Claude Code.
/// </summary>
public sealed class ClaudeCodeChatClient(string workingDirectory, TimeSpan? timeout = null) : IChatClient
{
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromMinutes(10);

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (options?.Tools is { Count: > 0 }) throw new NotSupportedException("claude -p runs here without tools: pass --no-tools.");
        var list = messages.ToList();
        var system = string.Join("\n\n", list.Where(m => m.Role == ChatRole.System).Select(m => m.Text));
        var prompt = Conversation(list.Where(m => m.Role != ChatRole.System).ToList());

        var psi = new ProcessStartInfo("claude")
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            WorkingDirectory = workingDirectory,
        };
        var args = new List<string>
        {
            "-p", "--output-format", "json", "--restricted", "--tools", "", "--strict-mcp-config", "--setting-sources", "",
            "--no-session-persistence",
        };
        if (options?.ModelId is { } model) args.AddRange(["--model", model]);
        if (options?.Reasoning?.Effort is { } effort) args.AddRange(["--effort", Effort(effort)]);
        if (system.Length > 0) args.AddRange(["--system-prompt", system]);
        if (options?.ResponseFormat is ChatResponseFormatJson { Schema: { } schema }) args.AddRange(["--json-schema", SchemaText(schema)]);
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        // The subscription pays only when Claude Code has no API key to fall back to.
        psi.Environment.Remove("ANTHROPIC_API_KEY");
        psi.Environment.Remove("ANTHROPIC_AUTH_TOKEN");

        var watch = Stopwatch.StartNew();
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("claude did not start");
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_timeout);
        try
        {
            var stdout = process.StandardOutput.ReadToEndAsync(timeoutCts.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeoutCts.Token);
            await process.StandardInput.WriteAsync(prompt.AsMemory(), timeoutCts.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeoutCts.Token);
            return Parse(await stdout, await stderr, options?.ModelId, watch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            if (cancellationToken.IsCancellationRequested) throw;
            throw new TimeoutException($"claude -p took longer than {_timeout.TotalMinutes:0} min");
        }
    }

    /// <summary>The schema without its "$schema" key: Claude Code's validator does not load the 2020-12 meta-schema.</summary>
    internal static string SchemaText(JsonElement schema)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(schema.GetRawText())!;
        if (node is System.Text.Json.Nodes.JsonObject obj) obj.Remove("$schema");
        return node.ToJsonString();
    }

    /// <summary>One user message as it is; a longer conversation (the answerer's language retry) as a transcript.</summary>
    private static string Conversation(IReadOnlyList<ChatMessage> messages)
    {
        if (messages.Count == 1) return messages[0].Text;
        var sb = new StringBuilder("The conversation so far:\n\n");
        foreach (var m in messages.SkipLast(1))
        {
            sb.AppendLine($"<{m.Role.Value}>").AppendLine(m.Text).AppendLine($"</{m.Role.Value}>").AppendLine();
        }
        sb.AppendLine("The user's new message:").AppendLine(messages[^1].Text);
        return sb.ToString();
    }

    private static string Effort(ReasoningEffort effort) => effort switch
    {
        ReasoningEffort.Low => "low",
        ReasoningEffort.Medium => "medium",
        ReasoningEffort.High => "high",
        _ => "medium",
    };

    internal static ChatResponse Parse(string stdout, string stderr, string? model, TimeSpan elapsed)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(stdout); }
        catch (JsonException) { throw new InvalidOperationException($"claude -p gave no JSON: {Trim(stdout)} {Trim(stderr)}"); }
        using (doc)
        {
            var root = doc.RootElement;
            var result = root.TryGetProperty("result", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() ?? "" : "";
            if (root.TryGetProperty("is_error", out var e) && e.ValueKind == JsonValueKind.True)
            {
                throw new InvalidOperationException($"claude -p failed ({Str(root, "subtype")}, {Str(root, "api_error_status")}): {Trim(result)} {Trim(stderr)}");
            }
            // With --json-schema the validated object is in structured_output; result holds the same JSON as text.
            var text = root.TryGetProperty("structured_output", out var s) && s.ValueKind == JsonValueKind.Object ? s.GetRawText() : result;
            var finish = Str(root, "stop_reason") == "refusal" ? ChatFinishReason.ContentFilter : ChatFinishReason.Stop;
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
            {
                ModelId = model,
                FinishReason = finish,
                Usage = Usage(root),
                AdditionalProperties = new()
                {
                    ["claude_code_cost_usd"] = root.TryGetProperty("total_cost_usd", out var c) ? c.GetDouble() : 0.0,
                    ["claude_code_turns"] = root.TryGetProperty("num_turns", out var t) ? t.GetInt32() : 0,
                    ["elapsed_ms"] = elapsed.TotalMilliseconds,
                },
            };
        }
    }

    /// <summary>Tokens as the API counts them: input includes what was written to and read from the cache.</summary>
    private static UsageDetails? Usage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var u) || u.ValueKind != JsonValueKind.Object) return null;
        long Get(string name) => u.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;
        var cacheRead = Get("cache_read_input_tokens");
        return new UsageDetails
        {
            InputTokenCount = Get("input_tokens") + Get("cache_creation_input_tokens") + cacheRead,
            CachedInputTokenCount = cacheRead,
            OutputTokenCount = Get("output_tokens"),
            TotalTokenCount = Get("input_tokens") + Get("cache_creation_input_tokens") + cacheRead + Get("output_tokens"),
        };
    }

    private static string? Str(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : null;

    private static string Trim(string s) => s.Length <= 500 ? s.Trim() : s[..500].Trim() + " …";

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("claude -p is used here without streaming.");

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }
}
