using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Services.Agent;

/// <summary>
/// הכלים שהסוכן יכול להפעיל. כלי קריאה בלבד, חוץ מ-save_calculation שדורש אישור.
/// כתובות מייל לא נשלחות למודל: הוא מקבל רק אם לשותף יש מייל.
/// </summary>
public class AgentToolbox : IAgentToolbox
{
    private const int ReadingsLimit = 12;
    private const int CalculationsLimit = 24;
    private const int UncalculatedLimit = 50;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly AppDbContext _db;
    private readonly CalculationService _calculations;

    public AgentToolbox(AppDbContext db, CalculationService calculations)
    {
        _db = db;
        _calculations = calculations;
    }

    public IReadOnlyList<AgentToolDefinition> Tools { get; } = BuildDefinitions();

    // ---------- הגדרות ----------

    private static List<AgentToolDefinition> BuildDefinitions()
    {
        return new List<AgentToolDefinition>
        {
            new("list_partners",
                "List all partners with their id, name, whether they are the primary partner, whether they are active, and whether they have an email address.",
                Schema()),

            new("get_tariffs",
                "Get the current tariff settings (VAT rate, electricity and water prices, fixed charges). Fixed distribution and supply prices are per month; the KVA price is per year.",
                Schema()),

            new("get_readings",
                $"List a partner's meter readings, newest first (up to {ReadingsLimit}). Each reading has an id, the period (both dates are included in the period), previous and current meter values, consumption, and whether it started a new meter.",
                Schema(
                    Required("partner_id"),
                    ("partner_id", Prop("integer", "The partner id from list_partners.")),
                    ("meter_type", Prop("string", "Optional filter.", "electricity", "water")))),

            new("get_calculations",
                $"List saved calculations (up to {CalculationsLimit}, newest first), optionally for one partner.",
                Schema(
                    Required(),
                    ("partner_id", Prop("integer", "Optional partner id.")))),

            new("list_uncalculated_readings",
                "List readings that have no saved calculation yet, or whose calculation is out of date because the readings changed after it was saved.",
                Schema(
                    Required(),
                    ("partner_id", Prop("integer", "Optional partner id.")))),

            new("detect_anomalies",
                "Check readings for unusual values using fixed rules: no consumption, daily consumption far above or below the recent average, gaps between periods, and mismatches between consecutive readings. Returns findings worth checking, not proven faults.",
                Schema(
                    Required(),
                    ("partner_id", Prop("integer", "Optional partner id.")),
                    ("include_history", Prop("boolean", "false (default): only each meter's latest reading. true: the whole history.")))),

            new("preview_calculation",
                "Calculate a bill for one reading WITHOUT saving it. Returns the exact amounts. Always use this for amounts; never calculate them yourself.",
                Schema(
                    Required("reading_id"),
                    ("reading_id", Prop("integer", "The reading id from get_readings or list_uncalculated_readings.")))),

            new("save_calculation",
                "Calculate and SAVE the bill for one reading, replacing an existing calculation for the same period. Optionally queues a report email for the partner and the primary partner. The user must approve this action before it runs.",
                Schema(
                    Required("reading_id"),
                    ("reading_id", Prop("integer", "The reading id.")),
                    ("send_email", Prop("boolean", "true (default): also queue the report email. false: save only."))),
                RequiresApproval: true)
        };
    }

    private static string[] Required(params string[] names) => names;

    private static JsonObject Prop(string type, string description, params string[] allowed)
    {
        var prop = new JsonObject { ["type"] = type, ["description"] = description };

        if (allowed.Length > 0)
        {
            var values = new JsonArray();
            foreach (var value in allowed) values.Add(value);
            prop["enum"] = values;
        }

        return prop;
    }

    private static JsonObject Schema() => Schema(Required());

    private static JsonObject Schema(string[] required, params (string Name, JsonObject Property)[] properties)
    {
        var props = new JsonObject();
        foreach (var (name, property) in properties) props[name] = property;

        var requiredArray = new JsonArray();
        foreach (var name in required) requiredArray.Add(name);

        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = props,
            ["required"] = requiredArray
        };
    }

    // ---------- הפעלה ----------

    public async Task<AgentToolResult> ExecuteAsync(string toolName, JsonObject input, CancellationToken ct)
    {
        try
        {
            return toolName switch
            {
                "list_partners" => Ok(await ListPartnersAsync(ct)),
                "get_tariffs" => Ok(await GetTariffsAsync(ct)),
                "get_readings" => Ok(await GetReadingsAsync(input, ct)),
                "get_calculations" => Ok(await GetCalculationsAsync(input, ct)),
                "list_uncalculated_readings" => Ok(await ListUncalculatedAsync(input, ct)),
                "detect_anomalies" => Ok(await DetectAnomaliesAsync(input, ct)),
                "preview_calculation" => Ok(await PreviewAsync(input, ct)),
                "save_calculation" => Ok(await SaveAsync(input, ct)),
                _ => Fail($"Unknown tool: {toolName}.")
            };
        }
        catch (CalculationException ex)
        {
            // ההודעה בעברית ומיועדת להצגה, והמודל מסביר אותה
            return Fail(ex.Message);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
        {
            return Fail($"Invalid input for {toolName}: {ex.Message}");
        }
    }

    private static AgentToolResult Ok(object data) =>
        new(JsonSerializer.Serialize(data, Json));

    private static AgentToolResult Fail(string message) => new(message, IsError: true);

    // ---------- כלי קריאה ----------

    private async Task<object> ListPartnersAsync(CancellationToken ct)
    {
        var partners = await _db.Partners.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);

        return partners.Select(p => new
        {
            id = p.Id,
            name = p.Name,
            isPrimary = p.IsPrimary,
            isActive = p.IsActive,
            hasEmail = !string.IsNullOrWhiteSpace(p.Email)
        });
    }

    private async Task<object> GetTariffsAsync(CancellationToken ct)
    {
        var t = await _db.UtilityTariffSettings.AsNoTracking().OrderBy(s => s.Id).FirstOrDefaultAsync(ct);

        if (t == null)
            return new { configured = false, note = "No tariffs were set yet." };

        return new
        {
            configured = true,
            vatRate = t.VatRate,
            electricityPricePerKwh = t.ElectricityPricePerKwh,
            electricityFixedDistributionPricePerMonth = t.ElectricityFixedDistributionPrice,
            electricityFixedSupplyPricePerMonth = t.ElectricityFixedSupplyPrice,
            electricityKvaPricePerYear = t.ElectricityKvaPrice,
            electricityKvaQuantity = t.ElectricityKvaQuantity,
            waterPricePerCubicMeter = t.WaterPricePerCubicMeter,
            waterSharedDifferenceForReferencePeriod = t.WaterSharedDifferenceFor60Days,
            waterDifferenceReferenceDays = t.WaterDifferenceReferenceDays
        };
    }

    private async Task<object> GetReadingsAsync(JsonObject input, CancellationToken ct)
    {
        var partnerId = RequiredInt(input, "partner_id");
        var meter = OptionalMeter(input);

        var query = _db.PartnerMeterReadings.AsNoTracking().Where(r => r.PartnerId == partnerId);

        if (meter.HasValue)
        {
            var meterValue = meter.Value;
            query = query.Where(r => r.MeterType == meterValue);
        }

        var readings = await query
            .OrderByDescending(r => r.PreviousReadingDate)
            .Take(ReadingsLimit)
            .ToListAsync(ct);

        return readings.Select(r => new
        {
            id = r.Id,
            meter = MeterName(r.MeterType),
            from = Date(r.PreviousReadingDate),
            to = Date(r.CurrentReadingDate),
            days = r.CurrentReadingDate.DayNumber - r.PreviousReadingDate.DayNumber + 1,
            previous = r.PreviousReading,
            current = r.CurrentReading,
            consumption = r.CurrentReading - r.PreviousReading,
            newMeter = r.IsMeterReplacement
        });
    }

    private async Task<object> GetCalculationsAsync(JsonObject input, CancellationToken ct)
    {
        var partnerId = OptionalInt(input, "partner_id");

        var query = _db.PartnerUtilityCalculations.AsNoTracking().AsQueryable();

        if (partnerId.HasValue)
            query = query.Where(c => c.PartnerId == partnerId.Value);

        var items = await query
            .OrderByDescending(c => c.CurrentReadingDate)
            .Take(CalculationsLimit)
            .ToListAsync(ct);

        return items.Select(c => new
        {
            id = c.Id,
            partnerId = c.PartnerId,
            meter = MeterName(c.MeterType),
            from = Date(c.PreviousReadingDate),
            to = Date(c.CurrentReadingDate),
            days = c.Days,
            subtotalBeforeVat = c.SubtotalBeforeVat,
            vat = c.VatAmount,
            total = c.TotalAmount,
            calculatedAtUtc = c.CalculatedAtUtc
        });
    }

    private async Task<object> ListUncalculatedAsync(JsonObject input, CancellationToken ct)
    {
        var partnerId = OptionalInt(input, "partner_id");

        var readingsQuery = _db.PartnerMeterReadings.AsNoTracking().AsQueryable();
        var calcQuery = _db.PartnerUtilityCalculations.AsNoTracking().AsQueryable();

        if (partnerId.HasValue)
        {
            readingsQuery = readingsQuery.Where(r => r.PartnerId == partnerId.Value);
            calcQuery = calcQuery.Where(c => c.PartnerId == partnerId.Value);
        }

        var readings = await readingsQuery.ToListAsync(ct);
        var calculations = await calcQuery.ToListAsync(ct);
        var names = await PartnerNamesAsync(ct);

        var keys = calculations
            .Select(c => new SavedCalculationKey(
                c.PartnerId, c.MeterType,
                c.PreviousReadingDate, c.CurrentReadingDate,
                c.PreviousReading, c.CurrentReading))
            .ToList();

        var result = new List<object>();

        foreach (var reading in readings.OrderByDescending(r => r.PreviousReadingDate))
        {
            var status = CalculationStatus.For(ToPoint(reading), keys);

            if (status == ReadingCalculationStatus.Current)
                continue;

            result.Add(new
            {
                readingId = reading.Id,
                partnerId = reading.PartnerId,
                partner = names.GetValueOrDefault(reading.PartnerId),
                meter = MeterName(reading.MeterType),
                from = Date(reading.PreviousReadingDate),
                to = Date(reading.CurrentReadingDate),
                status = status == ReadingCalculationStatus.None ? "not_calculated" : "out_of_date"
            });

            if (result.Count >= UncalculatedLimit)
                break;
        }

        return new { count = result.Count, readings = result };
    }

    private async Task<object> DetectAnomaliesAsync(JsonObject input, CancellationToken ct)
    {
        var partnerId = OptionalInt(input, "partner_id");
        var includeHistory = OptionalBool(input, "include_history") ?? false;

        var query = _db.PartnerMeterReadings.AsNoTracking().AsQueryable();

        if (partnerId.HasValue)
            query = query.Where(r => r.PartnerId == partnerId.Value);

        var readings = await query.ToListAsync(ct);
        var names = await PartnerNamesAsync(ct);

        var findings = AnomalyDetector.Analyze(readings.Select(ToPoint), latestOnly: !includeHistory);

        return new
        {
            checkedReadings = readings.Count,
            findingsCount = findings.Count,
            findings = findings.Select(f => new
            {
                readingId = f.ReadingId,
                partnerId = f.PartnerId,
                partner = names.GetValueOrDefault(f.PartnerId),
                meter = MeterName(f.MeterType),
                severity = f.Severity == AnomalySeverity.Warning ? "warning" : "info",
                code = f.Code,
                message = f.Message
            })
        };
    }

    private async Task<object> PreviewAsync(JsonObject input, CancellationToken ct)
    {
        var calculation = await _calculations.PreviewAsync(RequiredInt(input, "reading_id"), ct);
        var names = await PartnerNamesAsync(ct);

        return new
        {
            partner = names.GetValueOrDefault(calculation.PartnerId),
            meter = MeterName(calculation.MeterType),
            from = Date(calculation.PreviousReadingDate),
            to = Date(calculation.CurrentReadingDate),
            days = calculation.Days,
            partnersSharing = calculation.PartnerCountForAllocation,
            sharedWaterDifferenceCubicMeters = calculation.SharedWaterDifference,
            consumptionAmount = calculation.ConsumptionAmount,
            fixedAmount = calculation.FixedAmount,
            kvaAmount = calculation.KvaAmount,
            subtotalBeforeVat = calculation.SubtotalBeforeVat,
            vatRate = calculation.VatRate,
            vatAmount = calculation.VatAmount,
            total = calculation.TotalAmount
        };
    }

    // ---------- כלי כתיבה (באישור בלבד) ----------

    private async Task<object> SaveAsync(JsonObject input, CancellationToken ct)
    {
        var readingId = RequiredInt(input, "reading_id");
        var sendEmail = OptionalBool(input, "send_email") ?? true;

        var saved = await _calculations.SaveAsync(readingId, sendEmail, ct);

        return new
        {
            saved = true,
            calculationId = saved.Calculation.Id,
            total = saved.Calculation.TotalAmount,
            emailsQueued = saved.Emails?.Queued ?? 0,
            partnersWithoutEmail = saved.Emails?.SkippedNoEmail ?? new List<string>()
        };
    }

    public async Task<string> DescribeActionAsync(string toolName, JsonObject input, CancellationToken ct)
    {
        if (toolName != "save_calculation")
            return toolName;

        var readingId = RequiredInt(input, "reading_id");
        var sendEmail = OptionalBool(input, "send_email") ?? true;

        var calculation = await _calculations.PreviewAsync(readingId, ct);
        var names = await PartnerNamesAsync(ct);

        var replaces = await _db.PartnerUtilityCalculations.AnyAsync(c =>
            c.PartnerId == calculation.PartnerId &&
            c.MeterType == calculation.MeterType &&
            c.PreviousReadingDate == calculation.PreviousReadingDate &&
            c.CurrentReadingDate == calculation.CurrentReadingDate, ct);

        var kind = calculation.MeterType == MeterType.Electricity ? "חשמל" : "מים";
        var partner = names.GetValueOrDefault(calculation.PartnerId) ?? "שותף";

        var text = string.Create(Inv,
            $"שמירת חישוב {kind} עבור {partner}, התקופה {calculation.PreviousReadingDate:dd/MM/yyyy} עד {calculation.CurrentReadingDate:dd/MM/yyyy}. סה\"כ לתשלום: {calculation.TotalAmount:0.00} ₪.");

        text += sendEmail
            ? " יתווספו דוחות מייל לתור השליחה."
            : " ללא דוח מייל.";

        if (replaces)
            text += " חישוב קיים לאותה תקופה יוחלף.";

        return text;
    }

    // ---------- עזר ----------

    private async Task<Dictionary<int, string>> PartnerNamesAsync(CancellationToken ct) =>
        (await _db.Partners.AsNoTracking().ToListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);

    private static ReadingPoint ToPoint(PartnerMeterReading r) =>
        new(r.Id, r.PartnerId, r.MeterType,
            r.PreviousReadingDate, r.CurrentReadingDate,
            r.PreviousReading, r.CurrentReading, r.IsMeterReplacement);

    private static string MeterName(MeterType type) =>
        type == MeterType.Electricity ? "electricity" : "water";

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", Inv);

    private static int RequiredInt(JsonObject input, string name) =>
        OptionalInt(input, name)
        ?? throw new ArgumentException($"'{name}' is required and must be an integer.");

    private static int? OptionalInt(JsonObject input, string name)
    {
        var node = input[name];
        return node == null ? null : node.GetValue<int>();
    }

    private static bool? OptionalBool(JsonObject input, string name)
    {
        var node = input[name];
        return node == null ? null : node.GetValue<bool>();
    }

    private static MeterType? OptionalMeter(JsonObject input)
    {
        var value = input["meter_type"]?.GetValue<string>();

        return value switch
        {
            null or "" => null,
            "electricity" => MeterType.Electricity,
            "water" => MeterType.Water,
            _ => throw new ArgumentException("'meter_type' must be 'electricity' or 'water'.")
        };
    }
}
