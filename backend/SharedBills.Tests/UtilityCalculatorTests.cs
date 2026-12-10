using SharedBills.Api.Models;
using SharedBills.Api.Services;
using Xunit;

namespace SharedBills.Tests;

public class UtilityCalculatorTests
{
    private static UtilityTariffSettings Tariffs() => new()
    {
        VatRate = 0.18m,
        ElectricityPricePerKwh = 0.6m,
        ElectricityFixedDistributionPrice = 30m,
        ElectricityFixedSupplyPrice = 20m,
        ElectricityKvaPrice = 10m,
        ElectricityKvaQuantity = 40m,
        WaterPricePerCubicMeter = 9m,
        WaterSharedDifferenceFor60Days = 0.8m,
        WaterDifferenceReferenceDays = 60
    };

    // 1/10 עד 30/11 כולל שני התאריכים = 61 ימים, 3 שותפים
    private static readonly DateOnly Start = new(2026, 10, 1);
    private static readonly DateOnly End = new(2026, 11, 30);

    [Fact]
    public void Electricity_MatchesManualCalculation()
    {
        var r = UtilityCalculator.Calculate(new UtilityCalculationInput(
            MeterType.Electricity, Start, End, 1000m, 1450m, 3, Tariffs()));

        Assert.Equal(61, r.Days);
        // סכומי ביניים ב-4 ספרות, רק הסה"כ מעוגל לשתי ספרות
        Assert.Equal(270.0000m, r.ConsumptionAmount);
        Assert.Equal(33.4247m, r.FixedAmount);
        Assert.Equal(22.2831m, r.KvaAmount);
        Assert.Equal(325.7078m, r.SubtotalBeforeVat);
        Assert.Equal(58.6274m, r.VatAmount);
        Assert.Equal(384.34m, r.TotalAmount);
    }

    [Fact]
    public void Water_AddsProportionalSharedDifferencePerPartner()
    {
        var r = UtilityCalculator.Calculate(new UtilityCalculationInput(
            MeterType.Water, Start, End, 500m, 512m, 3, Tariffs()));

        // 0.8 * 61 / 60 / 3 = 0.2711
        Assert.Equal(0.2711m, r.SharedWaterDifference);
        Assert.Equal(110.44m, r.ConsumptionAmount);
        Assert.Equal(19.8792m, r.VatAmount);
        Assert.Equal(130.32m, r.TotalAmount);
    }

    [Fact]
    public void Electricity_FourDecimalPriceIsNotRoundedBeforeTotal()
    {
        var tariffs = Tariffs();
        tariffs.ElectricityPricePerKwh = 0.5383m;
        tariffs.ElectricityFixedDistributionPrice = 0m;
        tariffs.ElectricityFixedSupplyPrice = 0m;
        tariffs.ElectricityKvaPrice = 0m;

        var r = UtilityCalculator.Calculate(new UtilityCalculationInput(
            MeterType.Electricity, Start, End, 0m, 137m, 1, tariffs));

        // 137 × 0.5383 = 73.7471; מע"מ 13.274478 → 13.2745; סה"כ 87.0216 → 87.02
        Assert.Equal(73.7471m, r.ConsumptionAmount);
        Assert.Equal(13.2745m, r.VatAmount);
        Assert.Equal(87.02m, r.TotalAmount);
    }

    [Fact]
    public void Days_IncludeBothStartAndEndDates()
    {
        var r = UtilityCalculator.Calculate(new UtilityCalculationInput(
            MeterType.Water, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31),
            0m, 1m, 1, Tariffs()));

        Assert.Equal(31, r.Days);
    }

    [Fact]
    public void SingleDayPeriod_IsOneDay()
    {
        var day = new DateOnly(2026, 10, 5);

        var r = UtilityCalculator.Calculate(new UtilityCalculationInput(
            MeterType.Water, day, day, 0m, 1m, 1, Tariffs()));

        Assert.Equal(1, r.Days);
    }

    [Fact]
    public void EndBeforeStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => UtilityCalculator.Calculate(
            new UtilityCalculationInput(
                MeterType.Water, End, Start, 0m, 1m, 1, Tariffs())));
    }

    [Fact]
    public void ZeroPartners_Throws()
    {
        Assert.Throws<ArgumentException>(() => UtilityCalculator.Calculate(
            new UtilityCalculationInput(
                MeterType.Water, Start, End, 0m, 1m, 0, Tariffs())));
    }
}
