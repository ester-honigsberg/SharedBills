using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net;
using System.Net.Sockets;

namespace SharedBills.Api.Services.Auth;

/// <summary>שולח את קוד האיפוס ישירות (לא דרך התור), כי קוד שמתעכב עד שיש חיבור כבר לא רלוונטי.</summary>
public class PasswordResetMailer : IPasswordResetMailer
{
    private readonly EmailOptions _options;

    public PasswordResetMailer(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct)
    {
        if (!_options.IsConfigured) return false;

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

    public async Task SendCodeAsync(string toEmail, string code, CancellationToken ct)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mime.To.Add(MailboxAddress.Parse(toEmail));
        mime.Subject = "קוד לאיפוס הסיסמה";
        mime.Body = new BodyBuilder
        {
            HtmlBody =
                "<div dir=\"rtl\" style=\"font-family:Arial,sans-serif;\">" +
                "<p>התקבלה בקשה לאיפוס הסיסמה למערכת החשבונות.</p>" +
                $"<p style=\"font-size:24px;font-weight:bold;letter-spacing:4px;\" dir=\"ltr\">{WebUtility.HtmlEncode(code)}</p>" +
                "<p>הקוד תקף ל-15 דקות ואפשר להשתמש בו פעם אחת בלבד. אם לא ביקשת איפוס, אפשר להתעלם מההודעה.</p>" +
                "</div>"
        }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.Auto, ct);

        if (!string.IsNullOrWhiteSpace(_options.User))
            await client.AuthenticateAsync(_options.User, _options.Password, ct);

        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);
    }
}
