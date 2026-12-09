using Microsoft.AspNetCore.Mvc;
using SharedBills.Api.DTOs;
using SharedBills.Api.Services.Agent;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgentController : ControllerBase
{
    private readonly AgentService _agent;

    public AgentController(AgentService agent)
    {
        _agent = agent;
    }

    // האם העוזר מוגדר (יש מפתח API). לא בודק חיבור לאינטרנט.
    [HttpGet("status")]
    public IActionResult Status() =>
        Ok(new { configured = _agent.IsConfigured, model = _agent.Model });

    [HttpPost("messages")]
    public async Task<IActionResult> Send(
        [FromBody] AgentMessageRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _agent.SendAsync(request.ConversationId, request.Message, ct));
        }
        catch (AgentException ex)
        {
            return Failure(ex);
        }
    }

    // אישור או דחייה של פעולות שהעוזר ביקש לבצע
    [HttpPost("approvals")]
    public async Task<IActionResult> Resolve(
        [FromBody] AgentApprovalRequest request, CancellationToken ct)
    {
        try
        {
            var decisions = request.Decisions
                .Select(d => new ApprovalDecision(d.ToolUseId, d.Approved))
                .ToList();

            return Ok(await _agent.ResolveAsync(request.ConversationId, decisions, ct));
        }
        catch (AgentException ex)
        {
            return Failure(ex);
        }
    }

    [HttpDelete("conversations/{id}")]
    public IActionResult Reset(string id)
    {
        _agent.Reset(id);
        return NoContent();
    }

    private IActionResult Failure(AgentException ex) => ex.Kind switch
    {
        AgentFailure.BadRequest => BadRequest(ex.Message),
        AgentFailure.NotFound => NotFound(ex.Message),
        AgentFailure.Busy => Conflict(ex.Message),
        AgentFailure.NotConfigured => StatusCode(StatusCodes.Status503ServiceUnavailable, ex.Message),
        _ => StatusCode(StatusCodes.Status502BadGateway, ex.Message)
    };
}
