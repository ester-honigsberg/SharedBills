using System.Security.Cryptography;
using System.Text;

namespace SharedBills.Api.Services.Auth;

/// <summary>
/// מצב הכניסה בזיכרון השרת: אסימוני כניסה, נעילה אחרי ניסיונות כושלים וקוד איפוס.
/// הכול נמחק באתחול השרת, ואז נדרשת כניסה מחדש.
/// </summary>
public class AuthState
{
    public const int MaxFailures = 5;
    public const int MaxResetCodeAttempts = 5;
    public static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan ResetRequestCooldown = TimeSpan.FromSeconds(60);

    private readonly TimeProvider _time;
    private readonly TimeSpan _sessionLifetime;
    private readonly object _gate = new();

    private readonly Dictionary<string, DateTimeOffset> _sessions = new();
    private int _failures;
    private DateTimeOffset _lockedUntil;

    private byte[]? _resetCodeHash;
    private DateTimeOffset _resetExpires;
    private DateTimeOffset _lastResetIssued;
    private int _resetAttempts;

    // איפוס מקומי דרך קובץ ההגדרות מתבצע פעם אחת בכל הפעלה של השרת
    public bool LocalResetApplied { get; set; }

    public AuthState(TimeProvider time, TimeSpan sessionLifetime)
    {
        _time = time;
        _sessionLifetime = sessionLifetime;
    }

    // ---------- אסימוני כניסה ----------

    public string CreateSession()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        lock (_gate)
        {
            PruneExpired();
            _sessions[token] = _time.GetUtcNow() + _sessionLifetime;
        }

        return token;
    }

    /// <summary>בודק אסימון. כל שימוש מאריך את תוקפו (תוקף נע).</summary>
    public bool IsValid(string? token)
    {
        if (string.IsNullOrEmpty(token)) return false;

        lock (_gate)
        {
            if (!_sessions.TryGetValue(token, out var expires)) return false;

            var now = _time.GetUtcNow();
            if (expires <= now)
            {
                _sessions.Remove(token);
                return false;
            }

            _sessions[token] = now + _sessionLifetime;
            return true;
        }
    }

    public void Revoke(string? token)
    {
        if (token == null) return;
        lock (_gate) _sessions.Remove(token);
    }

    public void RevokeAll()
    {
        lock (_gate) _sessions.Clear();
    }

    private void PruneExpired()
    {
        var now = _time.GetUtcNow();
        foreach (var key in _sessions.Where(s => s.Value <= now).Select(s => s.Key).ToList())
            _sessions.Remove(key);
    }

    // ---------- נעילה אחרי ניסיונות כושלים ----------

    /// <summary>כמה זמן עוד הכניסה נעולה, או null אם אפשר לנסות.</summary>
    public TimeSpan? LockedFor()
    {
        lock (_gate)
        {
            var left = _lockedUntil - _time.GetUtcNow();
            return left > TimeSpan.Zero ? left : null;
        }
    }

    public void RegisterFailure()
    {
        lock (_gate)
        {
            _failures++;

            if (_failures >= MaxFailures)
            {
                // 30 שניות, ואז הכפלה עם כל כישלון נוסף, עד 15 דקות
                var seconds = Math.Min(30 * Math.Pow(2, _failures - MaxFailures), 15 * 60);
                _lockedUntil = _time.GetUtcNow().AddSeconds(seconds);
            }
        }
    }

    public void RegisterSuccess()
    {
        lock (_gate)
        {
            _failures = 0;
            _lockedUntil = default;
        }
    }

    // ---------- קוד איפוס (נשלח במייל) ----------

    /// <summary>מנפיק קוד בן 6 ספרות, או null אם ביקשו קוד לפני שעבר זמן ההמתנה.</summary>
    public string? IssueResetCode()
    {
        lock (_gate)
        {
            var now = _time.GetUtcNow();
            if (_resetCodeHash != null && now - _lastResetIssued < ResetRequestCooldown)
                return null;

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

            _resetCodeHash = Hash(code);
            _resetExpires = now + ResetCodeLifetime;
            _lastResetIssued = now;
            _resetAttempts = 0;
            return code;
        }
    }

    /// <summary>בודק קוד איפוס. קוד תקף נצרך (חד-פעמי), וכמה טעויות מבטלות אותו.</summary>
    public bool TryConsumeResetCode(string? code)
    {
        lock (_gate)
        {
            if (_resetCodeHash == null || _time.GetUtcNow() > _resetExpires)
            {
                _resetCodeHash = null;
                return false;
            }

            if (code != null && CryptographicOperations.FixedTimeEquals(Hash(code.Trim()), _resetCodeHash))
            {
                _resetCodeHash = null;
                return true;
            }

            if (++_resetAttempts >= MaxResetCodeAttempts)
                _resetCodeHash = null;

            return false;
        }
    }

    public void ClearResetCode()
    {
        lock (_gate) _resetCodeHash = null;
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
