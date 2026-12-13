using FitnessClub.API.Data;
using FitnessClub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Запись клиентов на занятия и отметки о посещении.</summary>
[ApiController]
[Authorize]
[Route("api/visits")]
public class VisitsController : ControllerBase
{
    private readonly AppDbContext _db;

    public VisitsController(AppDbContext db) => _db = db;

    /// <summary>Список записей за период.</summary>
    [HttpGet]
    public async Task<ActionResult<List<VisitDto>>> Get([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int? clientId)
    {
        var start = (from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
        var end = (to ?? DateTime.Today).Date;
        var query = _db.Visits.AsNoTracking()
            .Include(v => v.Client).Include(v => v.Class).AsQueryable();
        query = query.Where(v => v.VisitDate >= start && v.VisitDate <= end);
        if (clientId.HasValue) query = query.Where(v => v.ClientID == clientId.Value);

        var items = await query.OrderBy(v => v.VisitDate).ThenBy(v => v.VisitID).ToListAsync();
        return Ok(items.Select(ToDto).ToList());
    }

    /// <summary>Запись клиента на занятие.</summary>
    [HttpPost]
    public async Task<ActionResult<VisitDto>> Create(VisitCreateDto dto)
    {
        var date = dto.VisitDate.Date;
        if (date < DateTime.Today) return BadRequest(new { error = "Нельзя записаться на прошедшую дату" });

        var client = await _db.Clients.FindAsync(dto.ClientID);
        if (client == null) return BadRequest(new { error = "Клиент не найден" });
        var gymClass = await _db.Classes.FindAsync(dto.ClassID);
        if (gymClass == null) return BadRequest(new { error = "Занятие не найдено" });

        var weekday = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
        if (weekday != gymClass.Weekday)
            return BadRequest(new { error = "Дата не совпадает с днём недели занятия" });

        if (await _db.Visits.AnyAsync(v => v.ClientID == dto.ClientID && v.ClassID == dto.ClassID && v.VisitDate == date))
            return Conflict(new { error = "Клиент уже записан на это занятие" });

        var booked = await _db.Visits.CountAsync(v => v.ClassID == dto.ClassID && v.VisitDate == date);
        if (booked >= gymClass.Capacity)
            return Conflict(new { error = "На занятии нет свободных мест" });

        var membership = await _db.Memberships.Include(m => m.Type)
            .Where(m => m.ClientID == dto.ClientID && m.StartDate <= date && m.EndDate >= date)
            .OrderByDescending(m => m.EndDate).FirstOrDefaultAsync();
        if (membership == null)
            return BadRequest(new { error = "У клиента нет действующего абонемента" });
        if (membership.Type!.VisitsCount > 0 && membership.VisitsLeft <= 0)
            return BadRequest(new { error = "У абонемента закончились посещения" });

        var visit = new Visit { ClientID = dto.ClientID, ClassID = dto.ClassID, VisitDate = date, Attended = false };
        _db.Visits.Add(visit);
        await _db.SaveChangesAsync();
        await _db.Entry(visit).Reference(v => v.Client).LoadAsync();
        await _db.Entry(visit).Reference(v => v.Class).LoadAsync();
        return CreatedAtAction(nameof(Get), new { from = date, to = date }, ToDto(visit));
    }

    /// <summary>Изменение отметки о посещении.</summary>
    [HttpPut("{id:int}/attend")]
    public async Task<IActionResult> SetAttendance(int id, VisitAttendDto dto)
    {
        var visit = await _db.Visits.FindAsync(id);
        if (visit == null) return NotFound(new { error = "Запись не найдена" });
        if (visit.Attended == dto.Attended) return NoContent();

        var membership = await _db.Memberships
            .Where(m => m.ClientID == visit.ClientID && m.StartDate <= visit.VisitDate && m.EndDate >= visit.VisitDate)
            .OrderByDescending(m => m.EndDate).FirstOrDefaultAsync();

        if (dto.Attended && membership != null && membership.VisitsLeft > 0)
            membership.VisitsLeft--;
        else if (!dto.Attended && membership != null)
            membership.VisitsLeft++;

        visit.Attended = dto.Attended;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление записи на занятие.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var visit = await _db.Visits.FindAsync(id);
        if (visit == null) return NotFound(new { error = "Запись не найдена" });
        _db.Visits.Remove(visit);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static VisitDto ToDto(Visit v) => new()
    {
        VisitID = v.VisitID,
        ClientID = v.ClientID,
        ClientName = v.Client == null ? "" : $"{v.Client.LastName} {v.Client.FirstName}".Trim(),
        ClassID = v.ClassID,
        ClassTitle = v.Class?.Title ?? "",
        VisitDate = v.VisitDate,
        Attended = v.Attended
    };
}
