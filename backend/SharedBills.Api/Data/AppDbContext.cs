using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBills.Api.Models;

namespace SharedBills.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<UtilityTariffSettings> UtilityTariffSettings => Set<UtilityTariffSettings>();
    public DbSet<PartnerUtilityCalculation> PartnerUtilityCalculations => Set<PartnerUtilityCalculation>();
    public DbSet<PartnerMeterReading> PartnerMeterReadings => Set<PartnerMeterReading>();
    public DbSet<EmailOutboxMessage> EmailOutbox => Set<EmailOutboxMessage>();
    public DbSet<AuthSettings> AuthSettings => Set<AuthSettings>();

    // SQLite לא שומר את סוג הזמן, ולכן תאריכים חוזרים מהמסד כ-Unspecified
    // ונשלחים לדפדפן בלי "Z" - והדפדפן מציג אותם כשעה מקומית (פער של שעתיים).
    // כל השדות מסוג DateTime במערכת נשמרים ב-UTC, אז מסמנים אותם כ-UTC בקריאה.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    internal sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(
                v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        {
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Partner>().HasIndex(p => p.Name);

        modelBuilder.Entity<EmailOutboxMessage>().HasIndex(m => m.Status);

        modelBuilder.Entity<PartnerMeterReading>()
            .HasOne(m => m.Partner)
            .WithMany()
            .HasForeignKey(m => m.PartnerId);

        modelBuilder.Entity<PartnerUtilityCalculation>()
            .HasOne(c => c.Partner)
            .WithMany()
            .HasForeignKey(c => c.PartnerId);
    }
}