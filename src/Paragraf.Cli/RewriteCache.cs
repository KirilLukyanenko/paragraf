using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Paragraf.Cli;

/// <summary>
/// Eval only (<c>--rewrite-cache file</c>): keeps the rewriter's answers in a JSON file, so two retrieval runs read
/// the same rewritten queries and differ only in what the search does with them. Only calls to the rewrite model
/// are cached; the answer and the judge always run.
/// </summary>
public sealed class RewriteCache : DelegatingChatClient
{
    private readonly string path;
    private readonly string model;
    private readonly ConcurrentDictionary<string, string> entries;
    private readonly SemaphoreSlim save = new(1, 1);

    public RewriteCache(IChatClient inner, string path, string model) : base(inner)
    {
        this.path = path;
        this.model = model;
        entries = File.Exists(path)
            ? new(JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? [])
            : new();
    }

    public int Hits { get; private set; }

    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var list = messages.ToList();
        if (options?.ModelId != model) return await base.GetResponseAsync(list, options, cancellationToken);
        var key = Key(list);
        if (entries.TryGetValue(key, out var text))
        {
            Hits++;
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, text)) { ModelId = model };
        }
        var response = await base.GetResponseAsync(list, options, cancellationToken);
        entries[key] = response.Text;
        await save.WaitAsync(cancellationToken);
        try
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToDictionary(), new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
        }
        finally
        {
            save.Release();
        }
        return response;
    }

    private string Key(IReadOnlyList<ChatMessage> messages)
    {
        var text = model + "\n" + string.Join("\n---\n", messages.Select(m => $"{m.Role}: {m.Text}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];
    }
}
