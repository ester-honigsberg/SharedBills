namespace SharedBills.Api.Services.Auth;

/// <summary>הגדרות הכניסה. נטענות מהסעיף "Auth".</summary>
public class AuthOptions
{
    public int MinPasswordLength { get; set; } = 6;

    // כמה שעות של חוסר פעילות עד שנדרשת כניסה מחדש
    public int SessionHours { get; set; } = 12;

    // איפוס מקומי: כשהערך true השרת מוחק את הסיסמה בהפעלה הבאה, והמערכת מבקשת להגדיר חדשה.
    // יש להחזיר ל-false מיד אחר כך.
    public bool ResetPassword { get; set; }
}
