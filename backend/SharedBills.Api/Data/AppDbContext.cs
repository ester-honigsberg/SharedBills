using Microsoft.EntityFrameworkCore;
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