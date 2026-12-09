using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

/// <summary>
/// הודעת מייל שממתינה לשליחה. נשמרת במסד הנתונים כדי שהמערכת תעבוד גם בלי אינטרנט,
/// והשליחה תתבצע אוטומטית כשיש חיבור.
/// </summary>
public class EmailOutboxMessage
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string ToEmail { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string HtmlBody { get; set; } = string.Empty;

    // מזהה שמונע כפילות: אותו חישוב + אותו נמען. חישוב מחדש מחליף הודעה שעדיין ממתינה.
    [Required, MaxLength(300)]
    public string DedupeKey { get; set; } = string.Empty;

    public EmailStatus Status { get; set; } = EmailStatus.Pending;

    public int Attempts { get; set; }

    [MaxLength(1000)]
    public string? LastError { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? SentAtUtc { get; set; }
}

public enum EmailStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}
