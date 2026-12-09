using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace SharedBills.Api.Services.Agent;

/// <summary>לקוח HTTP ישיר ל-Messages API של Anthropic.</summary>
public class ClaudeMessagesClient : IClaudeMessagesClient
{
    private const string ApiVersion = "2023-06-01";

    private readonly HttpClient _http;
    private readonly AgentOptions _options;

    public ClaudeMessagesClient(HttpClient http, IOptions<AgentOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<JsonObject> CreateMessageAsync(ClaudeRequest request, CancellationToken ct)
    {
        if (!_options.IsConfigured)
            throw new AgentException(
                AgentFailure.NotConfigured,
                "העוזר החכם לא הוגדר. יש להזין מפתח API של Anthropic בהגדרות השרת.");

        var body = new JsonObject
        {
            ["model"] = _options.Model,
            ["max_tokens"] = _options.MaxTokens,
            ["system"] = request.System,
            ["tools"] = request.Tools.DeepClone(),
            ["messages"] = request.Messages.DeepClone()
        };

        using var message = new HttpRequestMessage(HttpMethod.Post, "v1/messages")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
        };

        message.Headers.Add("x-api-key", _options.ApiKey);
        message.Headers.Add("anthropic-version", ApiVersion);

        try
        {
            using var response = await _http.SendAsync(message, ct);
            var text = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
                throw MapError(response.StatusCode, text);

            return JsonNode.Parse(text)?.AsObject()
                   ?? throw new AgentException(AgentFailure.Unavailable, "התקבלה תשובה לא תקינה מהשירות.");
        }
        catch (HttpRequestException)
        {
            throw new AgentException(
                AgentFailure.Unavailable,
                "אין חיבור לאינטרנט, או שהשירות של Anthropic לא נגיש כרגע. שאר המערכת ממשיכה לעבוד כרגיל.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new AgentException(
                AgentFailure.Unavailable, "הבקשה לשירות לקחה יותר מדי זמן. אפשר לנסות שוב.");
        }
    }

    private static AgentException MapError(HttpStatusCode status, string body)
    {
        var detail = TryReadErrorMessage(body);

        return status switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                new AgentException(AgentFailure.Unavailable,
                    "מפתח ה-API של Anthropic אינו תקין או שאין לו הרשאה. יש לבדוק אותו בהגדרות השרת."),
            HttpStatusCode.TooManyRequests =>
                new AgentException(AgentFailure.Unavailable,
                    "חרגנו ממגבלת הבקשות של Anthropic. כדאי להמתין רגע ולנסות שוב."),
            _ when (int)status >= 500 =>
                new AgentException(AgentFailure.Unavailable,
                    "השירות של Anthropic לא זמין או עמוס כרגע. אפשר לנסות שוב בעוד רגע."),
            _ =>
                new AgentException(AgentFailure.Unavailable,
                    $"שגיאה מהשירות ({(int)status}): {detail ?? "ללא פירוט"}")
        };
    }

    private static string? TryReadErrorMessage(string body)
    {
        try
        {
            return JsonNode.Parse(body)?["error"]?["message"]?.GetValue<string>();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
