using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public record ProcessResult(int Sent, int StillPending, string? Info);

/// <summary>
/// שולח הודעות ממתינות מהתור.
/// - SMTP לא מוגדר או אין חיבור לאינטרנט: ההודעות נשארות ממתינות (לא נספר ניסיון).
/// - השרת זמין אבל ההתחברות או השליחה נכשלו: נספר ניסיון; אחרי MaxAttempts - "נכשלה".
/// </summary>
public class EmailOutboxProcessor
{
    private const int BatchSize = 20;

    private readonly AppDbContext _db;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailOutboxProcessor> _logger;

    public EmailOutboxProcessor(
        AppDbContext db,
        IOptions<EmailOptions> options,
        ILogger<EmailOutboxProcessor> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ProcessResult> ProcessPendingAsync(CancellationToken ct = default)
    {
        var pending = await _db.EmailOutbox
            .Where(m => m.Status == EmailStatus.Pending)
            .OrderBy(m => m.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0)
            return new ProcessResult(0, 0, null);

        // SMTP לא מוגדר / אין אינטרנט: זה לא ניסיון שליחה שנכשל, ההודעות ממתינות.
        // הסיבה נשמרת כדי שתוצג ברשימה ולא ייראה שהן "תקועות" בלי הסבר.
        if (!_options.IsConfigured)
            return await KeepPendingAsync(pending, "שרת המייל (SMTP) לא הוגדר. ההודעות ימתינו לשליחה.", ct);

        if (!await HasConnectivityAsync(ct))
            return await KeepPendingAsync(pending, "אין חיבור לשרת המייל. ההודעות ימתינו לשליחה.", ct);

        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, ct);

            if (!string.IsNullOrWhiteSpace(_options.User))
                await client.AuthenticateAsync(_options.User, _options.Password, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // השרת זמין אבל ההתחברות/ההזדהות נכשלה (למשל סיסמה שגויה) - זה ניסיון שליחה כושל
            _logger.LogWarning(ex, "התחברות לשרת המייל נכשלה");

            var failed = 0;
            foreach (var m in pending)
            {
                if (RegisterFailure(m, ex.Message))
                    failed++;
            }

            await _db.SaveChangesAsync(ct);
            return new ProcessResult(0, pending.Count - failed, "ההתחברות לשרת המייל נכשלה: " + ex.Message);
        }

        var sent = 0;
        var failedNow = 0;

        foreach (var message in pending)
        {
            try
            {
                await client.SendAsync(BuildMimeMessage(message), ct);

                message.Status = EmailStatus.Sent;
                message.SentAtUtc = DateTime.UtcNow;
                message.LastError = null;
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (RegisterFailure(message, ex.Message))
                    failedNow++;

                _logger.LogWarning(ex, "שליחת הודעה {Id} נכשלה", message.Id);
            }
        }

        await _db.SaveChangesAsync(ct);

        try { await client.DisconnectAsync(true, ct); }
        catch { /* אין חשיבות לכשל בניתוק */ }

        return new ProcessResult(sent, pending.Count - sent - failedNow, null);
    }

    /// <summary>
    /// רישום ניסיון שליחה כושל. אחרי MaxAttempts כשלונות ההודעה עוברת לסטטוס "נכשלה".
    /// מחזיר true אם ההודעה סומנה עכשיו ככושלת.
    /// </summary>
    private bool RegisterFailure(EmailOutboxMessage message, string error)
    {
        message.Attempts++;
        message.LastError = Truncate(error);

        if (message.Attempts < Math.Max(1, _options.MaxAttempts))
            return false;

        message.Status = EmailStatus.Failed;
        return true;
    }

    private async Task<ProcessResult> KeepPendingAsync(
        List<EmailOutboxMessage> pending, string reason, CancellationToken ct)
    {
        foreach (var m in pending)
            m.LastError = reason;

        await _db.SaveChangesAsync(ct);
        return new ProcessResult(0, pending.Count, reason);
    }

    private MimeMessage BuildMimeMessage(EmailOutboxMessage message)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.ToEmail));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();
        return mime;
    }

    // בדיקה זולה אם אפשר להגיע לשרת המייל (מונעת המתנות ארוכות כשאין אינטרנט)
    private async Task<bool> HasConnectivityAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(_options.Host, _options.Port, timeout.Token);
            return true;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    private static string Truncate(string text) =>
        text.Length <= 1000 ? text : text[..1000];
}
