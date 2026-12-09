namespace SharedBills.Api.Services;

/// <summary>הגדרות שליחת מייל (SMTP). נטענות מהסעיף "Email" בהגדרות.</summary>
public class EmailOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "חשבונות משותפים";

    // כל כמה שניות לבדוק אם יש הודעות ממתינות
    public int PollIntervalSeconds { get; set; } = 60;

    // אחרי כמה כשלונות בשליחה הודעה מסומנת ככושלת
    public int MaxAttempts { get; set; } = 5;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}

/// <summary>טקסט שמופיע בתחתית כל דוח (למשל פרטי חשבון לתשלום).</summary>
public class ReportOptions
{
    public string PaymentInstructions { get; set; } = string.Empty;
}
