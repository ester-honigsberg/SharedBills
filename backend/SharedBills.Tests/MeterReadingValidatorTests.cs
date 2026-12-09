using SharedBills.Api.Models;
using SharedBills.Api.Services;
using Xunit;

namespace SharedBills.Tests;

public class MeterReadingValidatorTests
{
    private static DateOnly D(int month, int day) => new(2026, month, day);

    private static PartnerMeterReading Existing(
        DateOnly from, DateOnly to, decimal previous, decimal current, bool replacement = false) =>
        new()
        {
            PreviousReadingDate = from,
            CurrentReadingDate = to,
            PreviousReading = previous,
            CurrentReading = current,
            IsMeterReplacement = replacement
        };

    private static MeterReadingInput Input(
        DateOnly from, DateOnly to, decimal previous, decimal current, bool replacement = false) =>
        new(from, to, previous, current, replacement);

    // תקופה קיימת: 1/8 עד 30/9, קריאות 1000 עד 1400
    private static List<PartnerMeterReading> OneExisting() => new()
    {
        Existing(D(8, 1), D(9, 30), 1000m, 1400m)
    };

    [Fact]
    public void FirstReading_IsValid()
    {
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(8, 1), D(9, 30), 0m, 100m), new List<PartnerMeterReading>()));
    }

    [Fact]
    public void NextDayStart_WithMatchingReading_IsValid()
    {
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(10, 1), D(11, 30), 1400m, 1900m), OneExisting()));
    }

    [Fact]
    public void SharedBoundaryDate_IsOverlap()
    {
        // 30/9 כלול בתקופה הקיימת, ולכן תקופה שמתחילה בו חופפת
        var error = MeterReadingValidator.Validate(
            Input(D(9, 30), D(10, 31), 1400m, 1900m), OneExisting());

        Assert.NotNull(error);
        Assert.Equal(ReadingValidationKind.Conflict, error!.Kind);
    }

    [Fact]
    public void RangeInsideExisting_IsOverlap()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(8, 10), D(8, 20), 1100m, 1200m), OneExisting());

        Assert.Equal(ReadingValidationKind.Conflict, error!.Kind);
    }

    [Fact]
    public void RangeCoveringExisting_IsOverlap()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(7, 1), D(10, 31), 0m, 2000m), OneExisting());

        Assert.Equal(ReadingValidationKind.Conflict, error!.Kind);
    }

    [Fact]
    public void EndingOnExistingStartDate_IsOverlap()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(7, 1), D(8, 1), 900m, 1000m), OneExisting());

        Assert.Equal(ReadingValidationKind.Conflict, error!.Kind);
    }

    [Fact]
    public void EndingDayBeforeExistingStart_IsValid()
    {
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(7, 1), D(7, 31), 900m, 1000m), OneExisting()));
    }

    [Fact]
    public void LowerReadingThanEarlierPeriod_IsRejected()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(10, 1), D(11, 30), 1200m, 1500m), OneExisting());

        Assert.Equal(ReadingValidationKind.BadRequest, error!.Kind);
        Assert.Contains("מונה חדש", error.Message);
    }

    [Fact]
    public void LowerReading_IsAllowed_WhenMeterReplaced()
    {
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(10, 1), D(11, 30), 0m, 300m, replacement: true), OneExisting()));
    }

    [Fact]
    public void AdjacentPeriod_WithHigherPreviousReading_IsRejected()
    {
        // רציפות: הקריאה הקודמת חייבת להיות זהה לקריאה האחרונה
        var error = MeterReadingValidator.Validate(
            Input(D(10, 1), D(11, 30), 1450m, 1900m), OneExisting());

        Assert.Equal(ReadingValidationKind.BadRequest, error!.Kind);
    }

    [Fact]
    public void GapBeforePeriod_AllowsHigherPreviousReading()
    {
        // יש פער בתאריכים (חודש לא נמדד), לכן הקריאה יכולה להיות גבוהה יותר
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(11, 1), D(11, 30), 1500m, 1900m), OneExisting()));
    }

    [Fact]
    public void CurrentReadingHigherThanLaterPeriodStart_IsRejected()
    {
        var existing = new List<PartnerMeterReading>
        {
            Existing(D(10, 1), D(11, 30), 1400m, 1800m)
        };

        var error = MeterReadingValidator.Validate(
            Input(D(8, 1), D(9, 30), 1000m, 1500m), existing);

        Assert.Equal(ReadingValidationKind.BadRequest, error!.Kind);
    }

    [Fact]
    public void LaterPeriodMarkedAsNewMeter_SkipsChecksAgainstIt()
    {
        var existing = new List<PartnerMeterReading>
        {
            Existing(D(10, 1), D(11, 30), 0m, 300m, replacement: true)
        };

        Assert.Null(MeterReadingValidator.Validate(
            Input(D(8, 1), D(9, 30), 1000m, 1500m), existing));
    }

    [Fact]
    public void EndDateBeforeStartDate_IsRejected()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(10, 5), D(10, 1), 1400m, 1500m), new List<PartnerMeterReading>());

        Assert.Equal(ReadingValidationKind.BadRequest, error!.Kind);
    }

    [Fact]
    public void SingleDayPeriod_IsValid()
    {
        Assert.Null(MeterReadingValidator.Validate(
            Input(D(10, 5), D(10, 5), 100m, 110m), new List<PartnerMeterReading>()));
    }

    [Fact]
    public void CurrentReadingLowerThanPrevious_IsRejected_EvenWhenMeterReplaced()
    {
        var error = MeterReadingValidator.Validate(
            Input(D(10, 1), D(10, 31), 50m, 10m, replacement: true), new List<PartnerMeterReading>());

        Assert.Equal(ReadingValidationKind.BadRequest, error!.Kind);
    }
}
