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
/// שולח הודעות ממתינות מהתור. אם אין חיבור לשרת המייל, לא עושה כלום וההודעות נשארות ממתינות.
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

        if (!_options.IsConfigured)
            return new ProcessResult(0, pending.Count, "שרת המייל (SMTP) לא הוגדר.");

        if (!await HasConnectivityAsync(ct))
            return new ProcessResult(0, pending.Count, "אין חיבור לשרת המייל. ההודעות ימתינו לשליחה.");

        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, ct);

            if (!string.IsNullOrWhiteSpace(_options.User))
                await client.AuthenticateAsync(_options.User, _options.Password, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // כשל התחברות/הזדהות אינו קשור להודעה עצמה - לא סופרים ניסיון, רק מתעדים
            _logger.LogWarning(ex, "התחברות לשרת המייל נכשלה");
            foreach (var m in pending)
                m.LastError = Truncate(ex.Message);
            await _db.SaveChangesAsync(ct);
            return new ProcessResult(0, pending.Count, "ההתחברות לשרת המייל נכשלה: " + ex.Message);
        }

        var sent = 0;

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
                message.Attempts++;
                message.LastError = Truncate(ex.Message);

                if (message.Attempts >= _options.MaxAttempts)
                    message.Status = EmailStatus.Failed;

                _logger.LogWarning(ex, "שליחת הודעה {Id} נכשלה", message.Id);
            }
        }

        await _db.SaveChangesAsync(ct);

        try { await client.DisconnectAsync(true, ct); }
        catch { /* אין חשיבות לכשל בניתוק */ }

        return new ProcessResult(sent, pending.Count - sent, null);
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
