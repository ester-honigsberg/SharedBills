
using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.Models;

public class Partner
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(200)]
    public string? Email { get; set; }

    // האם זה השותף שעל שמו רשום מונה החשמל הראשי?
    public bool IsPrimary { get; set; }

    // פרטי הבנק לתשלום (אופציונלי). נשמרים רק אצל השותף הראשי ומופיעים בדוח לשותף שחושב.
    [MaxLength(500)]
    public string? BankDetails { get; set; }

    // מאפשר להפסיק להשתמש בשותף בלי למחוק את ההיסטוריה שלו
    public bool IsActive { get; set; } = true;
}