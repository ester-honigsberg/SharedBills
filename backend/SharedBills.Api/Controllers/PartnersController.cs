
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedBills.Api.Data;
using SharedBills.Api.Models;

namespace SharedBills.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PartnersController : ControllerBase
{
    private readonly AppDbContext _context;

    public PartnersController(AppDbContext context)
    {
        _context = context;
    }

    // שליפת כל השותפים
    [HttpGet]
    public async Task<ActionResult<List<Partner>>> GetAll()
    {
        var partners = await _context.Partners
            .OrderBy(p => p.Id)
            .ToListAsync();

        return Ok(partners);
    }

    // הוספת שותף חדש
    [HttpPost]
    public async Task<ActionResult<Partner>> Create(Partner partner)
    {
        // שותף ראשי אחד בלבד: סימון שותף חדש כראשי מעביר אליו את התפקיד
        if (partner.IsPrimary)
        {
            await DemoteOtherPrimariesAsync(exceptId: 0);
        }

        NormalizeBankDetails(partner);

        _context.Partners.Add(partner);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetAll),
            new { id = partner.Id },
            partner);
    }

    // עדכון פרטי שותף
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Partner updatedPartner)
    {
        var partner = await _context.Partners.FindAsync(id);

        if (partner == null)
        {
            return NotFound("השותף לא נמצא.");
        }

        // סימון שותף כראשי מעביר אליו את התפקיד. ביטול הסימון מותר: אז אין שותף ראשי.
        if (updatedPartner.IsPrimary && !partner.IsPrimary)
        {
            await DemoteOtherPrimariesAsync(exceptId: id);
        }

        partner.Name = updatedPartner.Name;
        partner.Email = updatedPartner.Email;
        partner.IsPrimary = updatedPartner.IsPrimary;
        partner.IsActive = updatedPartner.IsActive;
        partner.BankDetails = updatedPartner.BankDetails;
        NormalizeBankDetails(partner);

        await _context.SaveChangesAsync();

        return Ok(partner);
    }

    private async Task DemoteOtherPrimariesAsync(int exceptId)
    {
        var others = await _context.Partners
            .Where(p => p.IsPrimary && p.Id != exceptId)
            .ToListAsync();

        foreach (var other in others)
        {
            other.IsPrimary = false;
            // פרטי הבנק שייכים לשותף הראשי הנוכחי בלבד
            other.BankDetails = null;
        }
    }

    // פרטי בנק נשמרים רק לשותף ראשי, ושדה ריק נשמר כ-null
    private static void NormalizeBankDetails(Partner partner)
    {
        partner.BankDetails = partner.IsPrimary && !string.IsNullOrWhiteSpace(partner.BankDetails)
            ? partner.BankDetails.Trim()
            : null;
    }
}
