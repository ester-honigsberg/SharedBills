namespace SharedBills.Api.Services.Auth;

/// <summary>שליחת קוד האיפוס במייל. הממשק מופרד כדי שאפשר יהיה לבדוק בלי שרת מייל.</summary>
public interface IPasswordResetMailer
{
    /// <summary>האם שרת המייל מוגדר ואפשר להגיע אליו עכשיו (כלומר יש חיבור).</summary>
    Task<bool> IsAvailableAsync(CancellationToken ct);

    Task SendCodeAsync(string toEmail, string code, CancellationToken ct);
}
