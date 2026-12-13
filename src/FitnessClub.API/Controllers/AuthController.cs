using FitnessClub.API.Data;
using FitnessClub.API.Models;
using FitnessClub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Авторизация пользователей API.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    /// <summary>Получение JWT-токена по логину и паролю.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Login == request.Login && u.IsActive);
        if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { error = "Неверный логин или пароль" });

        var (token, expires) = _tokens.Create(user);
        return Ok(new LoginResponse(token, user.FullName, user.Role, expires));
    }

    /// <summary>Сведения о текущем пользователе.</summary>
    [Authorize]
    [HttpGet("me")]
    public ActionResult Me() => Ok(new
    {
        login = User.Identity?.Name,
        fullName = User.FindFirst(System.Security.Claims.ClaimTypes.GivenName)?.Value,
        role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
    });
}
