using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services;

public record EnqueueResult(int Queued, List<string> SkippedNoEmail);

/// <summary>
/// יצירת הודעות מייל בתור השליחה. לא שולח כלום בעצמו - השליחה נעשית ב-EmailOutboxProcessor.
/// </summary>
public class EmailOutboxService
{
    private readonly AppDbContext _db;
    private readonly ReportOptions _report;

    public EmailOutboxService(AppDbContext db, IOptions<ReportOptions> report)
    {
        _db = db;
        _report = report.Value;
    }

    /// <summary>
    /// מוסיף לתור דוח עבור חישוב: לשותף הראשי ולשותף שחושב (פעם אחת אם זה אותו אדם).
    /// </summary>
    public async Task<EnqueueResult> EnqueueReportAsync(
        PartnerUtilityCalculation calculation, CancellationToken ct = default)
    {
        var partner = await _db.Partners.AsNoTracking()
            .FirstAsync(p => p.Id == calculation.PartnerId, ct);

        var primary = await _db.Partners.AsNoTracking()
            .FirstOrDefaultAsync(p => p.IsPrimary, ct);

        var recipients = new List<Partner> { partner };
        if (primary != null && primary.Id != partner.Id)
            recipients.Add(primary);

        // פרטי הבנק של השותף הראשי קודמים להגדרה הכללית שבקובץ ההגדרות
        var paymentInstructions = !string.IsNullOrWhiteSpace(primary?.BankDetails)
            ? primary!.BankDetails!
            : _report.PaymentInstructions;

        var report = UtilityReportBuilder.Build(calculation, partner.Name, paymentInstructions);

        var skipped = new List<string>();
        var queued = 0;

        foreach (var recipient in recipients)
        {
            if (string.IsNullOrWhiteSpace(recipient.Email))
            {
                skipped.Add(recipient.Name);
                continue;
            }

            var dedupeKey =
                $"{calculation.PartnerId}|{(int)calculation.MeterType}|" +
                $"{calculation.PreviousReadingDate:yyyy-MM-dd}|{calculation.CurrentReadingDate:yyyy-MM-dd}|" +
                recipient.Email.Trim().ToLowerInvariant();

            // חישוב מחדש מחליף הודעה קודמת שעדיין לא נשלחה
            var stale = await _db.EmailOutbox
                .Where(m => m.DedupeKey == dedupeKey && m.Status != EmailStatus.Sent)
                .ToListAsync(ct);
            _db.EmailOutbox.RemoveRange(stale);

            _db.EmailOutbox.Add(new EmailOutboxMessage
            {
                ToEmail = recipient.Email.Trim(),
                Subject = report.Subject,
                HtmlBody = report.Html,
                DedupeKey = dedupeKey
            });

            queued++;
        }

        await _db.SaveChangesAsync(ct);

        return new EnqueueResult(queued, skipped);
    }
}
