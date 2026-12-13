using FitnessClub.API.Data;
using FitnessClub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Расписание групповых занятий.</summary>
[ApiController]
[Authorize]
[Route("api/classes")]
public class ClassesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClassesController(AppDbContext db) => _db = db;

    /// <summary>Список занятий с фильтром по дню недели.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ClassDto>>> Get([FromQuery] int? weekday)
    {
        var today = DateTime.Today;
        var query = _db.Classes.AsNoTracking().Include(c => c.Trainer).AsQueryable();
        if (weekday is >= 1 and <= 7) query = query.Where(c => c.Weekday == weekday);

        var classes = await query.OrderBy(c => c.Weekday).ThenBy(c => c.StartTime).ToListAsync();
        var booked = await _db.Visits.Where(v => v.VisitDate >= today)
            .GroupBy(v => v.ClassID).Select(g => new { ClassID = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ClassID, x => x.Count);

        return Ok(classes.Select(c => ToDto(c, booked.GetValueOrDefault(c.ClassID))).ToList());
    }

    /// <summary>Добавление занятия. Доступно администратору.</summary>
    [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<ClassDto>> Create(ClassSaveDto dto)
    {
        var error = await Validate(dto);
        if (error != null) return BadRequest(new { error });
        var item = new GymClass();
        Apply(item, dto);
        _db.Classes.Add(item);
        await _db.SaveChangesAsync();
        await _db.Entry(item).Reference(c => c.Trainer).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = item.ClassID }, ToDto(item, 0));
    }

    /// <summary>Изменение занятия. Доступно администратору.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Update(int id, ClassSaveDto dto)
    {
        var item = await _db.Classes.FindAsync(id);
        if (item == null) return NotFound(new { error = "Занятие не найдено" });
        var error = await Validate(dto);
        if (error != null) return BadRequest(new { error });
        Apply(item, dto);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление занятия. Доступно администратору.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.Classes.FindAsync(id);
        if (item == null) return NotFound(new { error = "Занятие не найдено" });
        if (await _db.Visits.AnyAsync(v => v.ClassID == id))
            return Conflict(new { error = "На занятие записаны клиенты" });
        _db.Classes.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string?> Validate(ClassSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) return "Укажите название занятия";
        if (!await _db.Trainers.AnyAsync(t => t.TrainerID == dto.TrainerID)) return "Тренер не найден";
        if (dto.Weekday is < 1 or > 7) return "День недели должен быть от 1 до 7";
        if (!TimeSpan.TryParse(dto.StartTime, out _)) return "Время должно быть в формате ЧЧ:ММ";
        if (dto.DurationMin is < 15 or > 180) return "Длительность должна быть от 15 до 180 минут";
        if (string.IsNullOrWhiteSpace(dto.Hall)) return "Укажите зал";
        if (dto.Capacity <= 0) return "Количество мест должно быть положительным";
        return null;
    }

    private static void Apply(GymClass item, ClassSaveDto dto)
    {
        item.Title = dto.Title.Trim();
        item.TrainerID = dto.TrainerID;
        item.Weekday = (byte)dto.Weekday;
        item.StartTime = TimeSpan.Parse(dto.StartTime);
        item.DurationMin = dto.DurationMin;
        item.Hall = dto.Hall.Trim();
        item.Capacity = dto.Capacity;
        item.Description = dto.Description?.Trim();
    }

    private static ClassDto ToDto(GymClass c, int booked) => new()
    {
        ClassID = c.ClassID,
        Title = c.Title,
        TrainerID = c.TrainerID,
        TrainerName = c.Trainer == null ? "" : $"{c.Trainer.LastName} {c.Trainer.FirstName}".Trim(),
        Weekday = c.Weekday,
        StartTime = c.StartTime.ToString(@"hh\:mm"),
        DurationMin = c.DurationMin,
        Hall = c.Hall,
        Capacity = c.Capacity,
        Booked = booked
    };
}
