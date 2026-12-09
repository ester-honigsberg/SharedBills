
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
        if (partner.IsPrimary)
        {
            bool primaryExists = await _context.Partners
                .AnyAsync(p => p.IsPrimary);

            if (primaryExists)
            {
                return BadRequest("כבר קיים שותף ראשי במערכת.");
            }
        }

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

        if (updatedPartner.IsPrimary && !partner.IsPrimary)
        {
            bool primaryExists = await _context.Partners
                .AnyAsync(p => p.IsPrimary && p.Id != id);

            if (primaryExists)
            {
                return BadRequest("כבר קיים שותף ראשי במערכת.");
            }
        }

        partner.Name = updatedPartner.Name;
        partner.Email = updatedPartner.Email;
        partner.IsPrimary = updatedPartner.IsPrimary;
        partner.IsActive = updatedPartner.IsActive;

        await _context.SaveChangesAsync();

        return Ok(partner);
    }
}