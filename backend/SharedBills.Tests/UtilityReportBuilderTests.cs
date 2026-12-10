using SharedBills.Api.Models;
using SharedBills.Api.Services;
using Xunit;

namespace SharedBills.Tests;

public class UtilityReportBuilderTests
{
    private static PartnerUtilityCalculation ElectricityCalc() => new()
    {
        MeterType = MeterType.Electricity,
        PreviousReadingDate = new DateOnly(2026, 10, 1),
        CurrentReadingDate = new DateOnly(2026, 11, 30),
        PreviousReading = 1000m,
        CurrentReading = 1450m,
        Days = 61,
        VatRate = 0.18m,
        ElectricityPricePerKwh = 0.6m,
        ElectricityFixedDistributionPrice = 30m,
        ElectricityFixedSupplyPrice = 20m,
        ElectricityKvaPrice = 10m,
        ElectricityKvaQuantity = 40m,
        PartnerCountForAllocation = 3,
        ConsumptionAmount = 270.00m,
        FixedAmount = 33.42m,
        KvaAmount = 22.28m,
        SubtotalBeforeVat = 325.70m,
        VatAmount = 58.63m,
        TotalAmount = 384.33m
    };

    [Fact]
    public void Electricity_ReportContainsFilledValues()
    {
        var report = UtilityReportBuilder.Build(ElectricityCalc(), "כהן", "בנק 12");

        Assert.Contains("חשמל", report.Subject);
        Assert.Contains("כהן", report.Subject);
        Assert.Contains("01/10/2026", report.Html);
        Assert.Contains("30/11/2026", report.Html);
        Assert.Contains("384.33", report.Html);
        Assert.Contains("1.6438", report.Html);
        Assert.Contains("בנק 12", report.Html);
    }

    [Fact]
    public void PartnerName_IsHtmlEncoded()
    {
        var report = UtilityReportBuilder.Build(ElectricityCalc(), "<script>", "");

        Assert.DoesNotContain("<script>", report.Html);
        Assert.Contains("&lt;script&gt;", report.Html);
    }

    [Fact]
    public void Report_OmitsPaymentBlock_WhenNoInstructions()
    {
        var report = UtilityReportBuilder.Build(ElectricityCalc(), "כהן", "  ");

        Assert.DoesNotContain("נא להעביר", report.Html);
    }

    [Fact]
    public void Electricity_ShowsFourDecimalPriceAndIntermediateAmounts()
    {
        var c = ElectricityCalc();
        c.ElectricityPricePerKwh = 0.5383m;
        c.ConsumptionAmount = 242.235m;

        var report = UtilityReportBuilder.Build(c, "כהן", "");

        Assert.Contains("0.5383", report.Html);
        Assert.Contains("242.2350", report.Html);
        Assert.Contains("384.33", report.Html);
    }
}
