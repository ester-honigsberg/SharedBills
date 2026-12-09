using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace SharedBills.Api.Services.Agent;

public class AgentConversation
{
    public string Id { get; } = Guid.NewGuid().ToString("N");

    // היסטוריית ההודעות בפורמט של Messages API
    public JsonArray Messages { get; } = new();

    // מנעול שמונע שתי בקשות במקביל על אותה שיחה
    public SemaphoreSlim Gate { get; } = new(1, 1);

    // סבב שנעצר לאישור: כל הכלים שהמודל ביקש, ותוצאות מה שכבר בוצע
    public List<ToolUse>? Paused { get; set; }
    public Dictionary<string, AgentToolResult> Results { get; } = new();

    public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// שיחות בזיכרון השרת. הן אובדות בהפעלה מחדש, וזה מכוון:
/// אין צורך לשמור היסטוריית שיחה במסד הנתונים.
/// </summary>
public class AgentConversationStore
{
    private const int MaxConversations = 20;

    private readonly ConcurrentDictionary<string, AgentConversation> _items = new();

    public AgentConversation Create()
    {
        var conversation = new AgentConversation();
        _items[conversation.Id] = conversation;

        // פינוי השיחות הישנות ביותר
        while (_items.Count > MaxConversations)
        {
            var oldest = _items.Values.OrderBy(c => c.LastUsedUtc).First();
            _items.TryRemove(oldest.Id, out _);
        }

        return conversation;
    }

    public AgentConversation Get(string id)
    {
        if (_items.TryGetValue(id, out var conversation))
        {
            conversation.LastUsedUtc = DateTime.UtcNow;
            return conversation;
        }

        throw new AgentException(
            AgentFailure.NotFound,
            "השיחה לא נמצאה (ייתכן שהשרת הופעל מחדש). יש להתחיל שיחה חדשה.");
    }

    public bool Remove(string id) => _items.TryRemove(id, out _);
}
