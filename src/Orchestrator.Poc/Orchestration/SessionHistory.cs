using Microsoft.Extensions.AI;

namespace Orchestrator.Poc.Orchestration;

public sealed class SessionHistory
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, List<(ChatRole Role, string Text)>> sessions = [];

    public IReadOnlyList<ChatMessage> GetContext(Guid sessionId)
    {
        lock (gate)
        {
            return sessions.TryGetValue(sessionId, out var turns)
                ? turns.Select(turn => new ChatMessage(turn.Role, turn.Text)).ToArray()
                : [];
        }
    }

    public void AppendExchange(Guid sessionId, string prompt, string response)
    {
        lock (gate)
        {
            if (!sessions.TryGetValue(sessionId, out var turns))
            {
                turns = [];
                sessions.Add(sessionId, turns);
            }

            turns.Add((ChatRole.User, prompt));
            turns.Add((ChatRole.Assistant, response));
        }
    }

    public void Reset(Guid sessionId)
    {
        lock (gate)
        {
            sessions.Remove(sessionId);
        }
    }
}
