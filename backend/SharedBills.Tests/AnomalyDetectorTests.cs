using SharedBills.Api.Models;
using SharedBills.Api.Services;
using Xunit;

namespace SharedBills.Tests;

public class AnomalyDetectorTests
{
    private static DateOnly D(int month, int day) => new(2026, month, day);

    private static int _nextId = 1;

    // תקופה עם צריכה נתונה, באותו שותף ומונה חשמל
    private static ReadingPoint Period(
        DateOnly from, DateOnly to, decimal previous, decimal consumption, bool replacement = false) =>
        new(_nextId++, 1, MeterType.Electricity, from, to, previous, previous + consumption, replacement);

    // שלוש תקופות רגילות של 30 ימים בצריכה של 300 (10 ליום)
    private static List<ReadingPoint> Stable() => new()
    {
        Period(D(1, 1), D(1, 30), 0m, 300m),
        Period(D(1, 31), D(3, 1), 300m, 300m),
        Period(D(3, 2), D(3, 31), 600m, 300m)
    };

    [Fact]
    public void NormalConsumption_HasNoFindings()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 310m));

        Assert.Equal(0, AnomalyDetector.Analyze(list).Count);
    }

    [Fact]
    public void HighConsumption_IsWarning()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 900m));

        var findings = AnomalyDetector.Analyze(list);

        Assert.Equal(1, findings.Count);
        Assert.Equal("HighConsumption", findings[0].Code);
        Assert.Equal(AnomalySeverity.Warning, findings[0].Severity);
    }

    [Fact]
    public void LowConsumption_IsInfo()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 60m));

        var findings = AnomalyDetector.Analyze(list);

        Assert.Equal(1, findings.Count);
        Assert.Equal("LowConsumption", findings[0].Code);
        Assert.Equal(AnomalySeverity.Info, findings[0].Severity);
    }

    [Fact]
    public void ZeroConsumption_IsWarning()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 0m));

        var findings = AnomalyDetector.Analyze(list);

        Assert.Equal("ZeroConsumption", findings.Single().Code);
    }

    [Fact]
    public void NotEnoughHistory_DoesNotFlagHighConsumption()
    {
        var list = new List<ReadingPoint>
        {
            Period(D(1, 1), D(1, 30), 0m, 300m),
            Period(D(1, 31), D(3, 1), 300m, 5000m)
        };

        Assert.Equal(0, AnomalyDetector.Analyze(list).Count);
    }

    [Fact]
    public void DailyRate_UsesInclusiveDays()
    {
        // התקופה האחרונה ארוכה פי שניים (60 ימים) ולכן גם הצריכה הכפולה (600) היא רגילה
        var list = Stable();
        list.Add(Period(D(4, 1), D(5, 30), 900m, 600m));

        Assert.Equal(0, AnomalyDetector.Analyze(list).Count);
    }

    [Fact]
    public void GapBetweenPeriods_IsInfo()
    {
        var list = new List<ReadingPoint>
        {
            Period(D(1, 1), D(1, 30), 0m, 300m),
            Period(D(2, 10), D(3, 10), 350m, 300m)
        };

        var findings = AnomalyDetector.Analyze(list);

        Assert.Equal("GapBefore", findings.Single().Code);
        Assert.Contains("10 ימים", findings.Single().Message);
    }

    [Fact]
    public void ConsecutivePeriods_WithMismatchedReadings_AreWarned()
    {
        var list = new List<ReadingPoint>
        {
            Period(D(1, 1), D(1, 30), 0m, 300m),
            Period(D(1, 31), D(3, 1), 320m, 300m)
        };

        Assert.Equal("ReadingMismatch", AnomalyDetector.Analyze(list).Single().Code);
    }

    [Fact]
    public void ConsecutivePeriods_WithNewMeter_AreNotWarned()
    {
        var list = new List<ReadingPoint>
        {
            Period(D(1, 1), D(1, 30), 5000m, 300m),
            Period(D(1, 31), D(3, 1), 0m, 300m, replacement: true)
        };

        Assert.Equal(0, AnomalyDetector.Analyze(list).Count);
    }

    [Fact]
    public void LatestOnly_ChecksOnlyTheNewestReading()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 900m));
        list.Add(Period(D(5, 1), D(5, 30), 1800m, 300m));

        Assert.Equal(0, AnomalyDetector.Analyze(list, latestOnly: true).Count);
        Assert.Equal(1, AnomalyDetector.Analyze(list, latestOnly: false).Count);
    }

    [Fact]
    public void Series_AreAnalyzedSeparately_PerPartnerAndMeter()
    {
        var list = Stable();
        list.Add(Period(D(4, 1), D(4, 30), 900m, 310m));

        // מונה מים של אותו שותף עם היסטוריה קצרה: לא מושפע מהחשמל
        list.Add(new ReadingPoint(900, 1, MeterType.Water, D(4, 1), D(4, 30), 0m, 9000m, false));

        Assert.Equal(0, AnomalyDetector.Analyze(list).Count);
    }
}

public class CalculationStatusTests
{
    private static readonly DateOnly From = new(2026, 10, 1);
    private static readonly DateOnly To = new(2026, 11, 30);

    private static ReadingPoint Reading(decimal current = 1450m) =>
        new(1, 1, MeterType.Electricity, From, To, 1000m, current, false);

    private static SavedCalculationKey Saved(decimal current = 1450m) =>
        new(1, MeterType.Electricity, From, To, 1000m, current);

    [Fact]
    public void NoSavedCalculation_IsNone()
    {
        Assert.Equal(
            ReadingCalculationStatus.None,
            CalculationStatus.For(Reading(), new List<SavedCalculationKey>()));
    }

    [Fact]
    public void MatchingCalculation_IsCurrent()
    {
        Assert.Equal(
            ReadingCalculationStatus.Current,
            CalculationStatus.For(Reading(), new[] { Saved() }));
    }

    [Fact]
    public void ReadingChangedAfterCalculation_IsStale()
    {
        Assert.Equal(
            ReadingCalculationStatus.Stale,
            CalculationStatus.For(Reading(1500m), new[] { Saved() }));
    }

    [Fact]
    public void CalculationOfAnotherMeter_IsIgnored()
    {
        var water = new SavedCalculationKey(1, MeterType.Water, From, To, 1000m, 1450m);

        Assert.Equal(
            ReadingCalculationStatus.None,
            CalculationStatus.For(Reading(), new[] { water }));
    }
}
