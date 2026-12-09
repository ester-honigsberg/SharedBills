using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.DTOs;

public class AgentMessageRequest
{
    // ריק בתחילת שיחה חדשה
    public string? ConversationId { get; set; }

    [Required, MaxLength(4000)]
    public string Message { get; set; } = string.Empty;
}

public class AgentDecisionDto
{
    [Required]
    public string ToolUseId { get; set; } = string.Empty;

    public bool Approved { get; set; }
}

public class AgentApprovalRequest
{
    [Required]
    public string ConversationId { get; set; } = string.Empty;

    public List<AgentDecisionDto> Decisions { get; set; } = new();
}
