using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace Orchestrator.Poc.Evaluation;

public sealed record RoutingContext
{
    public required string Role { get; init; }
    public required string Text { get; init; }
}

public sealed record RoutingCase
{
    public required string Id { get; init; }
    public required string Category { get; init; }
    public required string Prompt { get; init; }
    public required string Expected { get; init; }
    public IReadOnlyList<RoutingContext> Context { get; init; } = [];

    public IReadOnlyList<ChatMessage> GetMessages() =>
        [.. Context.Select(turn => new ChatMessage(new ChatRole(turn.Role), turn.Text)), new(ChatRole.User, Prompt)];
}

public sealed record RoutingDataset(string Sha256, IReadOnlyList<RoutingCase> Cases)
{
    public const int Version = 1;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static async Task<RoutingDataset> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        var cases = new List<RoutingCase>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var reader = new StringReader(System.Text.Encoding.UTF8.GetString(bytes));
            while (reader.ReadLine() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                RoutingCase? item = JsonSerializer.Deserialize<RoutingCase>(line, JsonOptions);
                if (item is null || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    string.IsNullOrWhiteSpace(item.Category) || string.IsNullOrWhiteSpace(item.Prompt) ||
                    item.Expected is not ("General" or "Architecture" or "CSharp" or "ClarificationRequired") ||
                    item.Context is null || item.Context.Any(turn => turn is null ||
                        turn.Role is not ("user" or "assistant") || string.IsNullOrWhiteSpace(turn.Text)))
                {
                    throw new InvalidDataException("The routing dataset contains an invalid or duplicate case.");
                }

                cases.Add(item);
            }
        }
        catch (JsonException)
        {
            throw new InvalidDataException("The routing dataset contains invalid JSON or an unsupported schema.");
        }

        if (cases.Count < 30)
        {
            throw new InvalidDataException("The routing dataset must contain at least 30 labeled cases.");
        }

        return new RoutingDataset(Convert.ToHexStringLower(SHA256.HashData(bytes)), cases);
    }
}
