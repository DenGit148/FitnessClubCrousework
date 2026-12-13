using FitnessClub.API.Data;
using FitnessClub.API.Models;
using FitnessClub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Управление учётными записями пользователей.</summary>
[ApiController]
[Authorize(Roles = "Администратор")]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    /// <summary>Список пользователей.</summary>
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> Get()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Login).ToListAsync();
        return Ok(users.Select(ToDto).ToList());
    }

    /// <summary>Создание пользователя.</summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(UserSaveDto dto)
    {
        var error = await Validate(dto, null);
        if (error != null) return BadRequest(new { error });
        var user = new User
        {
            Login = dto.Login.Trim(),
            PasswordHash = PasswordHasher.Hash(dto.Password!),
            FullName = dto.FullName.Trim(),
            Role = dto.Role,
            IsActive = dto.IsActive
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = user.UserID }, ToDto(user));
    }

    /// <summary>Изменение пользователя.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UserSaveDto dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { error = "Пользователь не найден" });
        var error = await Validate(dto, id);
        if (error != null) return BadRequest(new { error });

        user.Login = dto.Login.Trim();
        user.FullName = dto.FullName.Trim();
        user.Role = dto.Role;
        user.IsActive = dto.IsActive;
        if (!string.IsNullOrWhiteSpace(dto.Password))
            user.PasswordHash = PasswordHasher.Hash(dto.Password);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление пользователя.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { error = "Пользователь не найден" });
        var currentId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        if (currentId == id) return Conflict(new { error = "Нельзя удалить текущую учётную запись" });
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string?> Validate(UserSaveDto dto, int? id)
    {
        if (string.IsNullOrWhiteSpace(dto.Login) || dto.Login.Length is < 4 or > 14)
            return "Логин должен содержать от 4 до 14 символов";
        if (string.IsNullOrWhiteSpace(dto.FullName)) return "Укажите ФИО пользователя";
        if (dto.Role is not ("Администратор" or "Сотрудник")) return "Некорректная роль";
        if (id == null && string.IsNullOrWhiteSpace(dto.Password)) return "Укажите пароль";
        if (!string.IsNullOrWhiteSpace(dto.Password) && dto.Password.Length is < 6 or > 20)
            return "Пароль должен содержать от 6 до 20 символов";
        if (await _db.Users.AnyAsync(u => u.Login == dto.Login.Trim() && u.UserID != id))
            return "Пользователь с таким логином уже существует";
        return null;
    }

    private static UserDto ToDto(User u) => new()
    {
        UserID = u.UserID,
        Login = u.Login,
        FullName = u.FullName,
        Role = u.Role,
        IsActive = u.IsActive
    };
}
