using System.Text.Json.Nodes;

namespace SharedBills.Api.Services.Agent;

public class AgentOptions
{
    // המפתח נשמר ב-appsettings.Local.json או במשתנה הסביבה ANTHROPIC_API_KEY
    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "claude-sonnet-5-5";

    public int MaxTokens { get; set; } = 2048;

    // מגבלת בטיחות: כמה סבבי "מודל, כלים" מותרים לבקשה אחת
    public int MaxToolRounds { get; set; } = 10;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}

/// <summary>הגדרת כלי שהסוכן יכול להפעיל.</summary>
/// <param name="RequiresApproval">פעולת כתיבה: לא מתבצעת בלי אישור מפורש של המשתמשת.</param>
public record AgentToolDefinition(
    string Name,
    string Description,
    JsonObject InputSchema,
    bool RequiresApproval = false);

public record AgentToolResult(string Content, bool IsError = false);

public record ToolUse(string Id, string Name, JsonObject Input);

public record AgentStep(string Tool, bool IsError);

/// <summary>פעולה שממתינה לאישור המשתמשת.</summary>
public record PendingApproval(string ToolUseId, string Tool, JsonObject Input, string Description);

public record ApprovalDecision(string ToolUseId, bool Approved);

/// <summary>תוצאת סבב: תשובת הסוכן, ו/או פעולות שממתינות לאישור.</summary>
public record AgentTurn(
    string ConversationId,
    string? Text,
    IReadOnlyList<AgentStep> Steps,
    IReadOnlyList<PendingApproval> PendingApprovals);

public enum AgentFailure
{
    NotConfigured,
    Unavailable,
    BadRequest,
    Busy,
    NotFound
}

/// <summary>כשל צפוי בסוכן. ההודעה בעברית וניתנת להצגה למשתמשת.</summary>
public class AgentException : Exception
{
    public AgentFailure Kind { get; }

    public AgentException(AgentFailure kind, string message) : base(message)
    {
        Kind = kind;
    }
}

public record ClaudeRequest(string System, JsonArray Messages, JsonArray Tools);

/// <summary>שליחת בקשה ל-Messages API. מופרד כדי שאפשר יהיה לבדוק את הלולאה בלי רשת.</summary>
public interface IClaudeMessagesClient
{
    Task<JsonObject> CreateMessageAsync(ClaudeRequest request, CancellationToken ct);
}

/// <summary>ארגז הכלים של הסוכן. מופרד כדי שאפשר יהיה לבדוק את הלולאה בלי מסד נתונים.</summary>
public interface IAgentToolbox
{
    IReadOnlyList<AgentToolDefinition> Tools { get; }

    Task<AgentToolResult> ExecuteAsync(string toolName, JsonObject input, CancellationToken ct);

    /// <summary>תיאור בעברית של פעולה שממתינה לאישור, כפי שיוצג למשתמשת.</summary>
    Task<string> DescribeActionAsync(string toolName, JsonObject input, CancellationToken ct);
}
