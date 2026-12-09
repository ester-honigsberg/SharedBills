
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UtilityTariffSettingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public UtilityTariffSettingsController(AppDbContext context)
    {
        _context = context;
    }

    // קבלת הגדרות התעריפים
    [HttpGet]
    public async Task<ActionResult<UtilityTariffSettings>> Get()
    {
        var settings = await _context.UtilityTariffSettings
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (settings == null)
        {
            settings = new UtilityTariffSettings();

            _context.UtilityTariffSettings.Add(settings);
            await _context.SaveChangesAsync();
        }

        return Ok(settings);
    }

    // עדכון הגדרות התעריפים
    [HttpPut]
    public async Task<ActionResult<UtilityTariffSettings>> Update(
        UtilityTariffSettings updatedSettings)
    {
        if (updatedSettings.VatRate < 0 ||
            updatedSettings.VatRate > 1)
        {
            return BadRequest("שיעור המע\"מ אינו תקין.");
        }

        if (updatedSettings.WaterDifferenceReferenceDays <= 0)
        {
            return BadRequest("מספר ימי הייחוס חייב להיות גדול מאפס.");
        }

        if (updatedSettings.ElectricityPricePerKwh < 0 ||
            updatedSettings.ElectricityFixedDistributionPrice < 0 ||
            updatedSettings.ElectricityFixedSupplyPrice < 0 ||
            updatedSettings.ElectricityKvaPrice < 0 ||
            updatedSettings.ElectricityKvaQuantity < 0 ||
            updatedSettings.WaterPricePerCubicMeter < 0 ||
            updatedSettings.WaterSharedDifferenceFor60Days < 0)
        {
            return BadRequest("תעריפים וערכים אינם יכולים להיות שליליים.");
        }

        var settings = await _context.UtilityTariffSettings
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (settings == null)
        {
            settings = new UtilityTariffSettings();
            _context.UtilityTariffSettings.Add(settings);
        }

        settings.VatRate = updatedSettings.VatRate;

        settings.ElectricityPricePerKwh =
            updatedSettings.ElectricityPricePerKwh;

        settings.ElectricityFixedDistributionPrice =
            updatedSettings.ElectricityFixedDistributionPrice;

        settings.ElectricityFixedSupplyPrice =
            updatedSettings.ElectricityFixedSupplyPrice;

        settings.ElectricityKvaPrice =
            updatedSettings.ElectricityKvaPrice;

        settings.ElectricityKvaQuantity =
            updatedSettings.ElectricityKvaQuantity;

        settings.WaterPricePerCubicMeter =
            updatedSettings.WaterPricePerCubicMeter;

        settings.WaterSharedDifferenceFor60Days =
            updatedSettings.WaterSharedDifferenceFor60Days;

        settings.WaterDifferenceReferenceDays =
            updatedSettings.WaterDifferenceReferenceDays;

        await _context.SaveChangesAsync();

        return Ok(settings);
    }
}