using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace SharedBills.Api.Services.Agent;

/// <summary>
/// לולאת הסוכן: שולחת את השיחה ל-Claude, מפעילה את הכלים שהוא מבקש ומחזירה את התוצאות.
/// פעולות כתיבה (RequiresApproval) אף פעם לא מתבצעות לפני שהמשתמשת אישרה אותן במפורש.
/// השער הזה נאכף בקוד, לא בהוראות למודל.
/// </summary>
public class AgentService
{
    private const int MaxUserMessageLength = 4000;
    private const int MaxToolResultChars = 20_000;

    private readonly IClaudeMessagesClient _client;
    private readonly IAgentToolbox _toolbox;
    private readonly AgentConversationStore _store;
    private readonly AgentOptions _options;

    public AgentService(
        IClaudeMessagesClient client,
        IAgentToolbox toolbox,
        AgentConversationStore store,
        IOptions<AgentOptions> options)
    {
        _client = client;
        _toolbox = toolbox;
        _store = store;
        _options = options.Value;
    }

    public bool IsConfigured => _options.IsConfigured;

    public string Model => _options.Model;

    public void Reset(string conversationId) => _store.Remove(conversationId);

    // ---------- הודעה חדשה ----------

    public async Task<AgentTurn> SendAsync(
        string? conversationId, string message, CancellationToken ct = default)
    {
        EnsureConfigured();

        message = message?.Trim() ?? "";

        if (message.Length == 0)
            throw new AgentException(AgentFailure.BadRequest, "ההודעה ריקה.");

        if (message.Length > MaxUserMessageLength)
            throw new AgentException(AgentFailure.BadRequest, "ההודעה ארוכה מדי.");

        var conversation = string.IsNullOrWhiteSpace(conversationId)
            ? _store.Create()
            : _store.Get(conversationId);

        await EnterAsync(conversation, ct);

        try
        {
            if (conversation.Paused != null)
                throw new AgentException(
                    AgentFailure.BadRequest,
                    "יש פעולה שממתינה לאישור. יש לאשר או לדחות אותה לפני שממשיכים.");

            CloseDanglingToolUses(conversation);

            var undo = AppendUserText(conversation, message);
            var steps = new List<AgentStep>();

            try
            {
                return await RunAsync(conversation, steps, ct);
            }
            catch (Exception) when (!HasAssistantReplyAfter(conversation, undo))
            {
                // הבקשה לא הגיעה למודל: מבטלים את ההודעה כדי שאפשר יהיה לנסות שוב
                undo.Revert();
                throw;
            }
        }
        finally
        {
            conversation.Gate.Release();
        }
    }

    // ---------- אישור או דחייה של פעולות ----------

    public async Task<AgentTurn> ResolveAsync(
        string conversationId,
        IReadOnlyList<ApprovalDecision> decisions,
        CancellationToken ct = default)
    {
        EnsureConfigured();

        var conversation = _store.Get(conversationId);
        await EnterAsync(conversation, ct);

        try
        {
            if (conversation.Paused == null)
                throw new AgentException(AgentFailure.BadRequest, "אין פעולה שממתינה לאישור.");

            var awaiting = conversation.Paused
                .Where(u => IsAwaitingApproval(conversation, u))
                .ToList();

            var decisionById = new Dictionary<string, bool>();

            foreach (var decision in decisions)
            {
                if (awaiting.All(u => u.Id != decision.ToolUseId))
                    throw new AgentException(
                        AgentFailure.BadRequest, "ההחלטה אינה שייכת לפעולה שממתינה לאישור.");

                decisionById[decision.ToolUseId] = decision.Approved;
            }

            var steps = new List<AgentStep>();

            foreach (var use in awaiting)
            {
                // פעולה בלי החלטה מפורשת נחשבת כדחויה
                var approved = decisionById.TryGetValue(use.Id, out var value) && value;

                if (approved)
                {
                    var result = await RunToolAsync(use, ct);
                    steps.Add(new AgentStep(use.Name, result.IsError));
                    conversation.Results[use.Id] = result;
                }
                else
                {
                    conversation.Results[use.Id] = new AgentToolResult(
                        "The user declined this action, so it was NOT performed. " +
                        "Do not try it again. Ask the user what they would like instead.");
                }
            }

            conversation.Messages.Add(ToolResultMessage(conversation.Paused, conversation.Results));
            conversation.Paused = null;
            conversation.Results.Clear();

            return await RunAsync(conversation, steps, ct);
        }
        finally
        {
            conversation.Gate.Release();
        }
    }

    // ---------- הלולאה ----------

    private async Task<AgentTurn> RunAsync(
        AgentConversation conversation, List<AgentStep> steps, CancellationToken ct)
    {
        var tools = BuildToolsArray();
        var system = AgentPrompts.System(DateOnly.FromDateTime(DateTime.Now));

        for (var round = 0; round < _options.MaxToolRounds; round++)
        {
            var response = await _client.CreateMessageAsync(
                new ClaudeRequest(system, conversation.Messages, tools), ct);

            var content = response["content"] as JsonArray ?? new JsonArray();

            conversation.Messages.Add(new JsonObject
            {
                ["role"] = "assistant",
                ["content"] = content.DeepClone()
            });

            var stopReason = response["stop_reason"]?.GetValue<string>();
            var uses = ExtractToolUses(content);

            if (stopReason != "tool_use" || uses.Count == 0)
            {
                CloseDanglingToolUses(conversation);
                return Final(conversation, content, stopReason, steps);
            }

            var results = new Dictionary<string, AgentToolResult>();
            var needApproval = new List<ToolUse>();

            foreach (var use in uses)
            {
                var definition = _toolbox.Tools.FirstOrDefault(t => t.Name == use.Name);

                if (definition == null)
                {
                    results[use.Id] = new AgentToolResult($"Unknown tool: {use.Name}.", IsError: true);
                    steps.Add(new AgentStep(use.Name, true));
                }
                else if (definition.RequiresApproval)
                {
                    needApproval.Add(use);
                }
                else
                {
                    var result = await RunToolAsync(use, ct);
                    results[use.Id] = result;
                    steps.Add(new AgentStep(use.Name, result.IsError));
                }
            }

            if (needApproval.Count > 0)
            {
                conversation.Paused = uses;
                conversation.Results.Clear();

                foreach (var pair in results)
                    conversation.Results[pair.Key] = pair.Value;

                return await PausedAsync(conversation, content, needApproval, steps, ct);
            }

            conversation.Messages.Add(ToolResultMessage(uses, results));
        }

        return new AgentTurn(
            conversation.Id,
            "הסוכן עצר אחרי מספר גדול של צעדים בלי לסיים. אפשר לנסח את הבקשה בצורה ממוקדת יותר.",
            steps,
            Array.Empty<PendingApproval>());
    }

    private async Task<AgentTurn> PausedAsync(
        AgentConversation conversation,
        JsonArray content,
        List<ToolUse> needApproval,
        List<AgentStep> steps,
        CancellationToken ct)
    {
        var pending = new List<PendingApproval>();

        foreach (var use in needApproval)
        {
            string description;

            try
            {
                description = await _toolbox.DescribeActionAsync(use.Name, use.Input, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                description = $"הפעולה {use.Name}";
            }

            pending.Add(new PendingApproval(use.Id, use.Name, use.Input, description));
        }

        var text = ExtractText(content);

        return new AgentTurn(
            conversation.Id,
            text.Length > 0 ? text : null,
            steps,
            pending);
    }

    private AgentTurn Final(
        AgentConversation conversation, JsonArray content, string? stopReason, List<AgentStep> steps)
    {
        var text = ExtractText(content);

        if (text.Length == 0)
        {
            text = stopReason == "refusal"
                ? "לא ניתן היה לענות על הבקשה הזו."
                : "לא התקבלה תשובה. אפשר לנסות לנסח מחדש.";
        }
        else if (stopReason == "max_tokens")
        {
            text += "\n\n(התשובה נקטעה. אפשר לבקש שאמשיך.)";
        }

        return new AgentTurn(conversation.Id, text, steps, Array.Empty<PendingApproval>());
    }

    // ---------- כלים ----------

    private async Task<AgentToolResult> RunToolAsync(ToolUse use, CancellationToken ct)
    {
        try
        {
            var result = await _toolbox.ExecuteAsync(use.Name, use.Input, ct);

            return result.Content.Length > MaxToolResultChars
                ? result with
                {
                    Content = result.Content[..MaxToolResultChars] +
                              "\n[truncated: the result was too long. Ask for a narrower query.]"
                }
                : result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new AgentToolResult($"The tool failed: {ex.Message}", IsError: true);
        }
    }

    private JsonArray BuildToolsArray()
    {
        var array = new JsonArray();

        foreach (var tool in _toolbox.Tools)
        {
            array.Add(new JsonObject
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["input_schema"] = tool.InputSchema.DeepClone()
            });
        }

        return array;
    }

    // ---------- עזר להודעות ----------

    private static bool IsAwaitingApproval(AgentConversation conversation, ToolUse use) =>
        !conversation.Results.ContainsKey(use.Id);

    private static List<ToolUse> ExtractToolUses(JsonArray content)
    {
        var uses = new List<ToolUse>();

        foreach (var block in content.OfType<JsonObject>())
        {
            if (block["type"]?.GetValue<string>() != "tool_use")
                continue;

            uses.Add(new ToolUse(
                block["id"]?.GetValue<string>() ?? "",
                block["name"]?.GetValue<string>() ?? "",
                block["input"] as JsonObject ?? new JsonObject()));
        }

        return uses;
    }

    private static string ExtractText(JsonArray content)
    {
        var builder = new StringBuilder();

        foreach (var block in content.OfType<JsonObject>())
        {
            if (block["type"]?.GetValue<string>() != "text")
                continue;

            var text = block["text"]?.GetValue<string>();

            if (!string.IsNullOrWhiteSpace(text))
            {
                if (builder.Length > 0) builder.Append("\n\n");
                builder.Append(text.Trim());
            }
        }

        return builder.ToString();
    }

    private static JsonObject ToolResultMessage(
        IEnumerable<ToolUse> uses, Dictionary<string, AgentToolResult> results)
    {
        var blocks = new JsonArray();

        foreach (var use in uses)
        {
            var result = results.TryGetValue(use.Id, out var found)
                ? found
                : new AgentToolResult("The tool was not run.", IsError: true);

            var block = new JsonObject
            {
                ["type"] = "tool_result",
                ["tool_use_id"] = use.Id,
                ["content"] = result.Content
            };

            if (result.IsError)
                block["is_error"] = true;

            blocks.Add(block);
        }

        return new JsonObject { ["role"] = "user", ["content"] = blocks };
    }

    /// <summary>
    /// אם ההיסטוריה מסתיימת בבקשת כלי שלא נענתה (למשל אחרי ביטול באמצע),
    /// ה-API היה דוחה את הבקשה הבאה. סוגרים אותה בתוצאת שגיאה.
    /// </summary>
    private static void CloseDanglingToolUses(AgentConversation conversation)
    {
        if (conversation.Messages.Count == 0 || conversation.Paused != null)
            return;

        if (conversation.Messages[^1] is not JsonObject last ||
            last["role"]?.GetValue<string>() != "assistant" ||
            last["content"] is not JsonArray content)
            return;

        var uses = ExtractToolUses(content);

        if (uses.Count == 0)
            return;

        var results = uses.ToDictionary(
            u => u.Id,
            _ => new AgentToolResult("The request was interrupted before this tool ran.", IsError: true));

        conversation.Messages.Add(ToolResultMessage(uses, results));
    }

    // ---------- הוספת טקסט משתמשת ----------

    private sealed class UserTextUndo
    {
        public required AgentConversation Conversation { get; init; }
        public required JsonArray? MergedInto { get; init; }
        public required JsonNode Added { get; init; }
        public required int MessageCountAfter { get; init; }

        public void Revert()
        {
            if (MergedInto != null)
                MergedInto.Remove(Added);
            else
                Conversation.Messages.Remove(Added);
        }
    }

    /// <summary>
    /// מוסיף את הודעת המשתמשת. אם ההודעה האחרונה בהיסטוריה היא כבר של המשתמשת
    /// (למשל תוצאות כלים אחרי כשל), מצרפים אליה, כדי לשמור על חלופת תפקידים תקינה.
    /// </summary>
    private static UserTextUndo AppendUserText(AgentConversation conversation, string text)
    {
        var block = new JsonObject { ["type"] = "text", ["text"] = text };

        if (conversation.Messages.Count > 0 &&
            conversation.Messages[^1] is JsonObject last &&
            last["role"]?.GetValue<string>() == "user" &&
            last["content"] is JsonArray existing)
        {
            existing.Add(block);

            return new UserTextUndo
            {
                Conversation = conversation,
                MergedInto = existing,
                Added = block,
                MessageCountAfter = conversation.Messages.Count
            };
        }

        var message = new JsonObject
        {
            ["role"] = "user",
            ["content"] = new JsonArray { block }
        };

        conversation.Messages.Add(message);

        return new UserTextUndo
        {
            Conversation = conversation,
            MergedInto = null,
            Added = message,
            MessageCountAfter = conversation.Messages.Count
        };
    }

    // אם נוספה הודעה אחרי הודעת המשתמשת, המודל כבר ענה ואין מה לבטל
    private static bool HasAssistantReplyAfter(AgentConversation conversation, UserTextUndo undo) =>
        conversation.Messages.Count > undo.MessageCountAfter;

    // ---------- בדיקות מקדימות ----------

    private void EnsureConfigured()
    {
        if (!_options.IsConfigured)
            throw new AgentException(
                AgentFailure.NotConfigured,
                "העוזר החכם לא הוגדר. יש להזין מפתח API של Anthropic בהגדרות השרת.");
    }

    private static async Task EnterAsync(AgentConversation conversation, CancellationToken ct)
    {
        if (!await conversation.Gate.WaitAsync(0, ct))
            throw new AgentException(AgentFailure.Busy, "העוזר עדיין עובד על הבקשה הקודמת.");
    }
}
