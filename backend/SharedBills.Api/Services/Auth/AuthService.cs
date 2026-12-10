using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services.Auth;

public enum AuthFailure { BadRequest, Unauthorized, Locked, Conflict }

/// <summary>כשל צפוי בכניסה. ההודעה בעברית וניתנת להצגה למשתמש.</summary>
public class AuthException : Exception
{
    public AuthFailure Kind { get; }

    public AuthException(AuthFailure kind, string message) : base(message)
    {
        Kind = kind;
    }
}

public record AuthStatus(bool PasswordSet);

public record ResetOptions(bool EmailAvailable, string? MaskedEmail, string Reason);

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly AuthState _state;
    private readonly AuthOptions _options;
    private readonly IPasswordResetMailer _mailer;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext db,
        AuthState state,
        IOptions<AuthOptions> options,
        IPasswordResetMailer mailer,
        ILogger<AuthService> logger)
    {
        _db = db;
        _state = state;
        _options = options.Value;
        _mailer = mailer;
        _logger = logger;
    }

    public async Task<AuthStatus> GetStatusAsync(CancellationToken ct)
    {
        await ApplyLocalResetIfRequestedAsync(ct);
        return new AuthStatus(await _db.AuthSettings.AnyAsync(ct));
    }

    /// <summary>הגדרת הסיסמה הראשונה (או אחרי איפוס מקומי). מחזיר אסימון כניסה.</summary>
    public async Task<string> SetupAsync(string password, CancellationToken ct)
    {
        await ApplyLocalResetIfRequestedAsync(ct);

        if (await _db.AuthSettings.AnyAsync(ct))
            throw new AuthException(AuthFailure.Conflict, "כבר הוגדרה סיסמה למערכת.");

        ValidateNewPassword(password);
        await SavePasswordAsync(password, ct);
        return _state.CreateSession();
    }

    public async Task<string> LoginAsync(string password, CancellationToken ct)
    {
        var locked = _state.LockedFor();
        if (locked != null)
            throw new AuthException(AuthFailure.Locked, LockedMessage(locked.Value));

        var settings = await _db.AuthSettings.OrderBy(a => a.Id).FirstOrDefaultAsync(ct);
        if (settings == null)
            throw new AuthException(AuthFailure.Conflict, "טרם הוגדרה סיסמה למערכת.");

        if (!PasswordHasher.Verify(password ?? string.Empty, settings.PasswordHash))
        {
            _state.RegisterFailure();

            var nowLocked = _state.LockedFor();
            throw new AuthException(
                nowLocked != null ? AuthFailure.Locked : AuthFailure.Unauthorized,
                nowLocked != null ? LockedMessage(nowLocked.Value) : "הסיסמה שגויה.");
        }

        _state.RegisterSuccess();
        return _state.CreateSession();
    }

    public async Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct)
    {
        var settings = await _db.AuthSettings.OrderBy(a => a.Id).FirstOrDefaultAsync(ct)
            ?? throw new AuthException(AuthFailure.Conflict, "טרם הוגדרה סיסמה למערכת.");

        if (!PasswordHasher.Verify(currentPassword ?? string.Empty, settings.PasswordHash))
            throw new AuthException(AuthFailure.Unauthorized, "הסיסמה הנוכחית שגויה.");

        ValidateNewPassword(newPassword);
        await SavePasswordAsync(newPassword, ct);
    }

    // ---------- שכחתי סיסמה ----------

    public async Task<ResetOptions> GetResetOptionsAsync(CancellationToken ct)
    {
        var primary = await _db.Partners.AsNoTracking()
            .FirstOrDefaultAsync(p => p.IsPrimary, ct);

        if (string.IsNullOrWhiteSpace(primary?.Email))
            return new ResetOptions(false, null, "לשותף הראשי לא הוגדרה כתובת דואר אלקטרוני.");

        if (!await _mailer.IsAvailableAsync(ct))
            return new ResetOptions(false, null, "אין חיבור לשרת הדואר האלקטרוני, או שהוא לא הוגדר.");

        return new ResetOptions(true, Mask(primary.Email), string.Empty);
    }

    public async Task RequestResetAsync(CancellationToken ct)
    {
        var options = await GetResetOptionsAsync(ct);
        if (!options.EmailAvailable)
            throw new AuthException(AuthFailure.Conflict, options.Reason);

        var primary = await _db.Partners.AsNoTracking().FirstAsync(p => p.IsPrimary, ct);

        var code = _state.IssueResetCode()
            ?? throw new AuthException(AuthFailure.Locked, "נשלח קוד לפני רגע. יש להמתין דקה לפני בקשה נוספת.");

        try
        {
            await _mailer.SendCodeAsync(primary.Email!, code, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _state.ClearResetCode();
            _logger.LogWarning(ex, "שליחת קוד האיפוס נכשלה");
            throw new AuthException(AuthFailure.Conflict, "שליחת הקוד נכשלה. אפשר לנסות שוב או לאפס מקומית.");
        }
    }

    public async Task<string> ConfirmResetAsync(string code, string newPassword, CancellationToken ct)
    {
        ValidateNewPassword(newPassword);

        if (!_state.TryConsumeResetCode(code))
            throw new AuthException(AuthFailure.Unauthorized, "הקוד שגוי או שפג תוקפו.");

        await SavePasswordAsync(newPassword, ct);
        _state.RegisterSuccess();
        return _state.CreateSession();
    }

    // ---------- פנימי ----------

    private void ValidateNewPassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < _options.MinPasswordLength)
            throw new AuthException(
                AuthFailure.BadRequest,
                $"הסיסמה חייבת להכיל לפחות {_options.MinPasswordLength} תווים.");

        if (password.Length > 100)
            throw new AuthException(AuthFailure.BadRequest, "הסיסמה ארוכה מדי.");
    }

    /// <summary>שומר סיסמה חדשה, ומנתק את כל הכניסות הקיימות.</summary>
    private async Task SavePasswordAsync(string password, CancellationToken ct)
    {
        var settings = await _db.AuthSettings.OrderBy(a => a.Id).FirstOrDefaultAsync(ct);

        if (settings == null)
        {
            settings = new AuthSettings();
            _db.AuthSettings.Add(settings);
        }

        settings.PasswordHash = PasswordHasher.Hash(password);
        settings.UpdatedUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        _state.RevokeAll();
    }

    private async Task ApplyLocalResetIfRequestedAsync(CancellationToken ct)
    {
        if (!_options.ResetPassword || _state.LocalResetApplied) return;

        _state.LocalResetApplied = true;

        var all = await _db.AuthSettings.ToListAsync(ct);
        _db.AuthSettings.RemoveRange(all);
        await _db.SaveChangesAsync(ct);
        _state.RevokeAll();

        _logger.LogWarning(
            "הסיסמה אופסה לפי Auth:ResetPassword. יש להחזיר את ההגדרה ל-false אחרי שמגדירים סיסמה חדשה.");
    }

    private static string LockedMessage(TimeSpan left) =>
        $"יותר מדי ניסיונות כושלים. אפשר לנסות שוב בעוד {Math.Max(1, (int)Math.Ceiling(left.TotalSeconds))} שניות.";

    private static string Mask(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[0] + new string('*', Math.Min(at - 1, 5)) + email[at..];
    }
}
