using FitnessClub.API.Data;
using FitnessClub.API.Models;
using FitnessClub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Сведения о тренерах.</summary>
[ApiController]
[Authorize]
[Route("api/trainers")]
public class TrainersController : ControllerBase
{
    private readonly AppDbContext _db;

    public TrainersController(AppDbContext db) => _db = db;

    /// <summary>Список тренеров.</summary>
    [HttpGet]
    public async Task<ActionResult<List<TrainerDto>>> Get([FromQuery] bool? activeOnly)
    {
        var query = _db.Trainers.AsNoTracking().AsQueryable();
        if (activeOnly == true) query = query.Where(t => t.IsActive);
        var items = await query.OrderBy(t => t.LastName).ToListAsync();
        return Ok(items.Select(ToDto).ToList());
    }

    /// <summary>Добавление тренера. Доступно администратору.</summary>
    [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<TrainerDto>> Create(TrainerSaveDto dto)
    {
        var error = Validate(dto);
        if (error != null) return BadRequest(new { error });
        var trainer = new Trainer
        {
            LastName = dto.LastName.Trim(),
            FirstName = dto.FirstName.Trim(),
            MiddleName = dto.MiddleName?.Trim(),
            Specialization = dto.Specialization.Trim(),
            Phone = dto.Phone.Trim(),
            IsActive = dto.IsActive
        };
        _db.Trainers.Add(trainer);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = trainer.TrainerID }, ToDto(trainer));
    }

    /// <summary>Изменение данных тренера. Доступно администратору.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Update(int id, TrainerSaveDto dto)
    {
        var trainer = await _db.Trainers.FindAsync(id);
        if (trainer == null) return NotFound(new { error = "Тренер не найден" });
        var error = Validate(dto);
        if (error != null) return BadRequest(new { error });
        trainer.LastName = dto.LastName.Trim();
        trainer.FirstName = dto.FirstName.Trim();
        trainer.MiddleName = dto.MiddleName?.Trim();
        trainer.Specialization = dto.Specialization.Trim();
        trainer.Phone = dto.Phone.Trim();
        trainer.IsActive = dto.IsActive;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление тренера. Доступно администратору.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Delete(int id)
    {
        var trainer = await _db.Trainers.FindAsync(id);
        if (trainer == null) return NotFound(new { error = "Тренер не найден" });
        if (await _db.Classes.AnyAsync(c => c.TrainerID == id))
            return Conflict(new { error = "За тренером закреплены занятия" });
        _db.Trainers.Remove(trainer);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static string? Validate(TrainerSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.FirstName))
            return "Фамилия и имя обязательны";
        if (string.IsNullOrWhiteSpace(dto.Specialization)) return "Укажите специализацию";
        if (!Validation.IsPhone(dto.Phone)) return "Телефон должен быть в формате +7 и 10 цифр";
        return null;
    }

    private static TrainerDto ToDto(Trainer t) => new()
    {
        TrainerID = t.TrainerID,
        FullName = $"{t.LastName} {t.FirstName} {t.MiddleName}".Trim(),
        Specialization = t.Specialization,
        Phone = t.Phone,
        IsActive = t.IsActive
    };
}
