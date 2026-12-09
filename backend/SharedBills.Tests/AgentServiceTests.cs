using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using SharedBills.Api.Services.Agent;
using Xunit;

namespace SharedBills.Tests;

public class AgentServiceTests
{
    // ---------- כלים מדומים ----------

    private sealed class FakeToolbox : IAgentToolbox
    {
        public int ReadRuns;
        public int WriteRuns;
        public string ReadOutput = "[]";
        public bool ThrowOnRead;

        public IReadOnlyList<AgentToolDefinition> Tools { get; } = new List<AgentToolDefinition>
        {
            new("list_things", "read", new JsonObject { ["type"] = "object" }),
            new("do_write", "write", new JsonObject { ["type"] = "object" }, RequiresApproval: true)
        };

        public Task<AgentToolResult> ExecuteAsync(string toolName, JsonObject input, CancellationToken ct)
        {
            if (toolName == "do_write")
            {
                WriteRuns++;
                return Task.FromResult(new AgentToolResult("written"));
            }

            ReadRuns++;

            if (ThrowOnRead)
                throw new InvalidOperationException("boom");

            return Task.FromResult(new AgentToolResult(ReadOutput));
        }

        public Task<string> DescribeActionAsync(string toolName, JsonObject input, CancellationToken ct) =>
            Task.FromResult("תיאור הפעולה");
    }

    // תשובות Claude מתוסרטות. כל בקשה נשמרת כעותק, כי ההיסטוריה משתנה אחרי כל קריאה.
    private sealed class FakeClaude : IClaudeMessagesClient
    {
        private readonly Queue<object> _script = new();
        public readonly List<JsonArray> Requests = new();

        public void Reply(JsonObject response) => _script.Enqueue(response);
        public void Fail(Exception ex) => _script.Enqueue(ex);

        public Task<JsonObject> CreateMessageAsync(ClaudeRequest request, CancellationToken ct)
        {
            Requests.Add((JsonArray)request.Messages.DeepClone());

            if (_script.Count == 0)
                throw new InvalidOperationException("No scripted reply left.");

            var next = _script.Dequeue();

            if (next is Exception ex)
                throw ex;

            return Task.FromResult((JsonObject)next);
        }
    }

    private static JsonObject TextReply(string text, string stop = "end_turn") => new()
    {
        ["stop_reason"] = stop,
        ["content"] = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = text } }
    };

    private static JsonObject ToolReply(params (string Id, string Name)[] uses)
    {
        var content = new JsonArray { new JsonObject { ["type"] = "text", ["text"] = "בודקת." } };

        foreach (var (id, name) in uses)
        {
            content.Add(new JsonObject
            {
                ["type"] = "tool_use",
                ["id"] = id,
                ["name"] = name,
                ["input"] = new JsonObject()
            });
        }

        return new JsonObject { ["stop_reason"] = "tool_use", ["content"] = content };
    }

    private static (AgentService Service, FakeClaude Claude, FakeToolbox Toolbox, AgentConversationStore Store)
        Create(int maxRounds = 10, string apiKey = "test-key")
    {
        var claude = new FakeClaude();
        var toolbox = new FakeToolbox();
        var store = new AgentConversationStore();

        var service = new AgentService(
            claude, toolbox, store,
            Options.Create(new AgentOptions { ApiKey = apiKey, MaxToolRounds = maxRounds }));

        return (service, claude, toolbox, store);
    }

    private static JsonObject LastMessage(JsonArray messages) => (JsonObject)messages[messages.Count - 1]!;

    private static JsonObject ToolResultBlock(JsonObject message, int index) =>
        (JsonObject)((JsonArray)message["content"]!)[index]!;

    // כלל של ה-API: כל tool_use חייב לקבל tool_result בהודעה שמיד אחריו
    private static void AssertToolUsesAnswered(JsonArray messages)
    {
        for (var i = 0; i < messages.Count; i++)
        {
            var message = (JsonObject)messages[i]!;

            if (message["role"]!.GetValue<string>() != "assistant")
                continue;

            var ids = ((JsonArray)message["content"]!)
                .OfType<JsonObject>()
                .Where(b => b["type"]!.GetValue<string>() == "tool_use")
                .Select(b => b["id"]!.GetValue<string>())
                .ToList();

            if (ids.Count == 0)
                continue;

            Assert.True(i + 1 < messages.Count, "tool_use without a following message");

            var next = (JsonObject)messages[i + 1]!;
            Assert.Equal("user", next["role"]!.GetValue<string>());

            var answered = ((JsonArray)next["content"]!)
                .OfType<JsonObject>()
                .Where(b => b["type"]!.GetValue<string>() == "tool_result")
                .Select(b => b["tool_use_id"]!.GetValue<string>())
                .ToList();

            Assert.Equal(string.Join(",", ids), string.Join(",", answered));
        }
    }

    // ---------- בדיקות ----------

    [Fact]
    public async Task ReadOnlyTool_RunsAndReturnsFinalText()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("t1", "list_things")));
        claude.Reply(TextReply("סיימתי"));

        var turn = await service.SendAsync(null, "מה המצב?");

        Assert.Equal("סיימתי", turn.Text);
        Assert.Equal(0, turn.PendingApprovals.Count);
        Assert.Equal(1, toolbox.ReadRuns);
        Assert.Equal(1, turn.Steps.Count);
        Assert.Equal(2, claude.Requests.Count);

        var result = ToolResultBlock(LastMessage(claude.Requests[1]), 0);
        Assert.Equal("t1", result["tool_use_id"]!.GetValue<string>());

        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task WriteTool_PausesAndDoesNotRunUntilApproved()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write")));

        var turn = await service.SendAsync(null, "שמרי");

        Assert.Equal(1, turn.PendingApprovals.Count);
        Assert.Equal("w1", turn.PendingApprovals[0].ToolUseId);
        Assert.Equal("תיאור הפעולה", turn.PendingApprovals[0].Description);
        Assert.Equal(0, toolbox.WriteRuns);
        Assert.Equal(1, claude.Requests.Count);

        claude.Reply(TextReply("נשמר"));

        var after = await service.ResolveAsync(
            turn.ConversationId, new[] { new ApprovalDecision("w1", true) });

        Assert.Equal(1, toolbox.WriteRuns);
        Assert.Equal("נשמר", after.Text);
        Assert.Equal(0, after.PendingApprovals.Count);

        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task DeclinedWriteTool_NeverRuns_AndModelIsTold()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write")));

        var turn = await service.SendAsync(null, "שמרי");

        claude.Reply(TextReply("בסדר, לא שמרתי"));

        var after = await service.ResolveAsync(
            turn.ConversationId, new[] { new ApprovalDecision("w1", false) });

        Assert.Equal(0, toolbox.WriteRuns);
        Assert.Equal("בסדר, לא שמרתי", after.Text);

        var result = ToolResultBlock(LastMessage(claude.Requests[1]), 0);
        Assert.Contains("declined", result["content"]!.GetValue<string>());

        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task MissingDecision_IsTreatedAsDeclined()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write")));

        var turn = await service.SendAsync(null, "שמרי");

        claude.Reply(TextReply("ok"));
        await service.ResolveAsync(turn.ConversationId, Array.Empty<ApprovalDecision>());

        Assert.Equal(0, toolbox.WriteRuns);
    }

    [Fact]
    public async Task MixedTools_ReadRunsAtOnce_AndResultsKeepOriginalOrder()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write"), ("r1", "list_things")));

        var turn = await service.SendAsync(null, "בדקי ושמרי");

        Assert.Equal(1, toolbox.ReadRuns);
        Assert.Equal(0, toolbox.WriteRuns);
        Assert.Equal(1, turn.PendingApprovals.Count);

        claude.Reply(TextReply("הכול בוצע"));
        await service.ResolveAsync(turn.ConversationId, new[] { new ApprovalDecision("w1", true) });

        var message = LastMessage(claude.Requests[1]);
        Assert.Equal("w1", ToolResultBlock(message, 0)["tool_use_id"]!.GetValue<string>());
        Assert.Equal("r1", ToolResultBlock(message, 1)["tool_use_id"]!.GetValue<string>());

        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task ApprovalForUnknownToolUse_IsRejected_AndNothingRuns()
    {
        var (service, claude, toolbox, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write")));

        var turn = await service.SendAsync(null, "שמרי");

        var error = await Assert.ThrowsAsync<AgentException>(() =>
            service.ResolveAsync(turn.ConversationId, new[] { new ApprovalDecision("other", true) }));

        Assert.Equal(AgentFailure.BadRequest, error.Kind);
        Assert.Equal(0, toolbox.WriteRuns);
    }

    [Fact]
    public async Task SendingWhilePaused_IsRejected()
    {
        var (service, claude, _, _) = Create();
        claude.Reply(ToolReply(("w1", "do_write")));

        var turn = await service.SendAsync(null, "שמרי");

        var error = await Assert.ThrowsAsync<AgentException>(() =>
            service.SendAsync(turn.ConversationId, "עוד משהו"));

        Assert.Equal(AgentFailure.BadRequest, error.Kind);
    }

    [Fact]
    public async Task ResolveWithoutPendingAction_IsRejected()
    {
        var (service, claude, _, _) = Create();
        claude.Reply(TextReply("שלום"));

        var turn = await service.SendAsync(null, "היי");

        var error = await Assert.ThrowsAsync<AgentException>(() =>
            service.ResolveAsync(turn.ConversationId, new[] { new ApprovalDecision("w1", true) }));

        Assert.Equal(AgentFailure.BadRequest, error.Kind);
    }

    [Fact]
    public async Task UnknownTool_ReturnsErrorResult_ToTheModel()
    {
        var (service, claude, _, _) = Create();
        claude.Reply(ToolReply(("x1", "delete_everything")));
        claude.Reply(TextReply("אי אפשר"));

        await service.SendAsync(null, "מחקי הכול");

        var result = ToolResultBlock(LastMessage(claude.Requests[1]), 0);
        Assert.True(result["is_error"]!.GetValue<bool>());
        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task ToolException_BecomesErrorResult_NotACrash()
    {
        var (service, claude, toolbox, _) = Create();
        toolbox.ThrowOnRead = true;
        claude.Reply(ToolReply(("r1", "list_things")));
        claude.Reply(TextReply("הייתה תקלה"));

        var turn = await service.SendAsync(null, "בדקי");

        Assert.Equal("הייתה תקלה", turn.Text);
        Assert.True(turn.Steps[0].IsError);
        Assert.True(ToolResultBlock(LastMessage(claude.Requests[1]), 0)["is_error"]!.GetValue<bool>());
    }

    [Fact]
    public async Task ToolRoundsAreCapped()
    {
        var (service, claude, _, _) = Create(maxRounds: 3);

        for (var i = 0; i < 5; i++)
            claude.Reply(ToolReply(($"r{i}", "list_things")));

        var turn = await service.SendAsync(null, "בדקי בלי סוף");

        Assert.Equal(3, claude.Requests.Count);
        Assert.Contains("עצר", turn.Text!);
    }

    [Fact]
    public async Task LongToolResult_IsTruncated()
    {
        var (service, claude, toolbox, _) = Create();
        toolbox.ReadOutput = new string('x', 30_000);
        claude.Reply(ToolReply(("r1", "list_things")));
        claude.Reply(TextReply("ok"));

        await service.SendAsync(null, "בדקי");

        var content = ToolResultBlock(LastMessage(claude.Requests[1]), 0)["content"]!.GetValue<string>();
        Assert.True(content.Length < 21_000);
        Assert.Contains("truncated", content);
    }

    [Fact]
    public async Task ModelFailure_OnFirstCall_RevertsTheUserMessage_SoRetryWorks()
    {
        var (service, claude, _, store) = Create();
        var conversation = store.Create();

        claude.Fail(new AgentException(AgentFailure.Unavailable, "אין אינטרנט"));

        var error = await Assert.ThrowsAsync<AgentException>(() =>
            service.SendAsync(conversation.Id, "שלום"));

        Assert.Equal(AgentFailure.Unavailable, error.Kind);
        Assert.Equal(0, conversation.Messages.Count);

        claude.Reply(TextReply("היי"));
        var turn = await service.SendAsync(conversation.Id, "שלום");

        Assert.Equal("היי", turn.Text);
        Assert.Equal(2, conversation.Messages.Count);
    }

    [Fact]
    public async Task ToolUseCutByMaxTokens_IsClosed_SoTheConversationContinues()
    {
        var (service, claude, _, _) = Create();
        claude.Reply(new JsonObject
        {
            ["stop_reason"] = "max_tokens",
            ["content"] = new JsonArray
            {
                new JsonObject { ["type"] = "text", ["text"] = "התחלתי" },
                new JsonObject
                {
                    ["type"] = "tool_use", ["id"] = "cut1", ["name"] = "list_things",
                    ["input"] = new JsonObject()
                }
            }
        });

        var first = await service.SendAsync(null, "שאלה ארוכה");
        Assert.Contains("נקטעה", first.Text!);

        claude.Reply(TextReply("בהמשך"));
        await service.SendAsync(first.ConversationId, "תמשיכי");

        claude.Requests.ForEach(AssertToolUsesAnswered);
    }

    [Fact]
    public async Task NotConfigured_IsReportedClearly()
    {
        var (service, _, _, _) = Create(apiKey: "");

        var error = await Assert.ThrowsAsync<AgentException>(() => service.SendAsync(null, "היי"));

        Assert.Equal(AgentFailure.NotConfigured, error.Kind);
    }

    [Fact]
    public async Task EmptyMessage_IsRejected()
    {
        var (service, _, _, _) = Create();

        var error = await Assert.ThrowsAsync<AgentException>(() => service.SendAsync(null, "   "));

        Assert.Equal(AgentFailure.BadRequest, error.Kind);
    }

    [Fact]
    public async Task UnknownConversation_IsNotFound()
    {
        var (service, _, _, _) = Create();

        var error = await Assert.ThrowsAsync<AgentException>(() =>
            service.SendAsync("does-not-exist", "היי"));

        Assert.Equal(AgentFailure.NotFound, error.Kind);
    }
}
