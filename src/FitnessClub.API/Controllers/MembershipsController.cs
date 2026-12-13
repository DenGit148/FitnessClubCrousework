using FitnessClub.API.Data;
using FitnessClub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Учёт абонементов клиентов.</summary>
[ApiController]
[Authorize]
[Route("api/memberships")]
public class MembershipsController : ControllerBase
{
    private readonly AppDbContext _db;

    public MembershipsController(AppDbContext db) => _db = db;

    /// <summary>Список абонементов с фильтром по клиенту и состоянию.</summary>
    [HttpGet]
    public async Task<ActionResult<List<MembershipDto>>> Get([FromQuery] int? clientId, [FromQuery] string? status)
    {
        var today = DateTime.Today;
        var query = _db.Memberships.AsNoTracking()
            .Include(m => m.Client).Include(m => m.Type).AsQueryable();

        if (clientId.HasValue) query = query.Where(m => m.ClientID == clientId.Value);
        if (status == "active") query = query.Where(m => m.StartDate <= today && m.EndDate >= today);
        else if (status == "expired") query = query.Where(m => m.EndDate < today);

        var items = await query.OrderByDescending(m => m.StartDate).ToListAsync();
        return Ok(items.Select(m => MembershipMapper.Map(m, today)).ToList());
    }

    /// <summary>Оформление абонемента. Доступно администратору.</summary>
    [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<MembershipDto>> Create(MembershipSaveDto dto)
    {
        var type = await _db.MembershipTypes.FindAsync(dto.TypeID);
        if (type == null) return BadRequest(new { error = "Вид абонемента не найден" });
        if (!await _db.Clients.AnyAsync(c => c.ClientID == dto.ClientID))
            return BadRequest(new { error = "Клиент не найден" });
        if (dto.StartDate == default) return BadRequest(new { error = "Укажите дату начала" });

        var membership = new Membership
        {
            ClientID = dto.ClientID,
            TypeID = dto.TypeID,
            StartDate = dto.StartDate.Date,
            EndDate = dto.StartDate.Date.AddDays(type.DurationDays),
            VisitsLeft = dto.VisitsLeft ?? type.VisitsCount,
            Amount = dto.Amount ?? type.Price
        };
        _db.Memberships.Add(membership);
        await _db.SaveChangesAsync();

        var created = await _db.Memberships.AsNoTracking()
            .Include(m => m.Client).Include(m => m.Type)
            .FirstAsync(m => m.MembershipID == membership.MembershipID);
        return CreatedAtAction(nameof(Get), new { clientId = created.ClientID },
            MembershipMapper.Map(created, DateTime.Today));
    }

    /// <summary>Изменение абонемента. Доступно администратору.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Update(int id, MembershipSaveDto dto)
    {
        var membership = await _db.Memberships.FindAsync(id);
        if (membership == null) return NotFound(new { error = "Абонемент не найден" });
        var type = await _db.MembershipTypes.FindAsync(dto.TypeID);
        if (type == null) return BadRequest(new { error = "Вид абонемента не найден" });
        if (dto.StartDate == default) return BadRequest(new { error = "Укажите дату начала" });

        membership.ClientID = dto.ClientID;
        membership.TypeID = dto.TypeID;
        membership.StartDate = dto.StartDate.Date;
        membership.EndDate = dto.StartDate.Date.AddDays(type.DurationDays);
        membership.VisitsLeft = dto.VisitsLeft ?? membership.VisitsLeft;
        membership.Amount = dto.Amount ?? type.Price;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление абонемента. Доступно администратору.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Delete(int id)
    {
        var membership = await _db.Memberships.FindAsync(id);
        if (membership == null) return NotFound(new { error = "Абонемент не найден" });
        _db.Memberships.Remove(membership);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
