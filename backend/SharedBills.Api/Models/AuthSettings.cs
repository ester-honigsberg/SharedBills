using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

/// <summary>סיסמת הכניסה למערכת (שורה אחת). נשמר רק hash, אף פעם לא הסיסמה עצמה.</summary>
public class AuthSettings
{
    public int Id { get; set; }

    [Required, MaxLength(300)]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
