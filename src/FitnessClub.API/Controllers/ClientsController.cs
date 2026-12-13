using FitnessClub.API.Data;
using FitnessClub.API.Models;
using FitnessClub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Работа со сведениями о клиентах.</summary>
[ApiController]
[Authorize]
[Route("api/clients")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClientsController(AppDbContext db) => _db = db;

    /// <summary>Список клиентов с поиском по ФИО, телефону и виду абонемента.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ClientDto>>> GetClients([FromQuery] string? search, [FromQuery] int? membershipTypeId)
    {
        var today = DateTime.Today;
        var query = _db.Clients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(c => c.LastName.Contains(value) || c.FirstName.Contains(value) ||
                                     c.Phone.Contains(value));
        }

        if (membershipTypeId.HasValue)
            query = query.Where(c => c.Memberships.Any(m => m.TypeID == membershipTypeId &&
                                                            m.StartDate <= today && m.EndDate >= today));

        var clients = await query
            .Include(c => c.Memberships).ThenInclude(m => m.Type)
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .ToListAsync();

        return Ok(clients.Select(c => ToDto(c, today)).ToList());
    }

    /// <summary>Карточка клиента с абонементами и последними посещениями.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientDetailsDto>> GetClient(int id)
    {
        var today = DateTime.Today;
        var client = await _db.Clients.AsNoTracking()
            .Include(c => c.Memberships).ThenInclude(m => m.Type)
            .Include(c => c.Visits).ThenInclude(v => v.Class)
            .FirstOrDefaultAsync(c => c.ClientID == id);

        if (client == null) return NotFound(new { error = "Клиент не найден" });

        var dto = new ClientDetailsDto
        {
            ClientID = client.ClientID,
            FullName = FullName(client.LastName, client.FirstName, client.MiddleName),
            Phone = client.Phone,
            BirthDate = client.BirthDate,
            Email = client.Email
        };
        var current = client.Memberships.Where(m => m.StartDate <= today && m.EndDate >= today)
            .OrderByDescending(m => m.EndDate).FirstOrDefault();
        if (current != null)
        {
            dto.CurrentMembership = current.Type?.Name;
            dto.MembershipEnd = current.EndDate;
            dto.VisitsLeft = current.VisitsLeft;
        }
        dto.Memberships = client.Memberships.OrderByDescending(m => m.StartDate)
            .Select(m => MembershipMapper.Map(m, today)).ToList();
        dto.Visits = client.Visits.OrderByDescending(v => v.VisitDate).Take(10)
            .Select(v => new VisitDto
            {
                VisitID = v.VisitID,
                ClientID = v.ClientID,
                ClientName = FullName(client.LastName, client.FirstName, client.MiddleName),
                ClassID = v.ClassID,
                ClassTitle = v.Class?.Title ?? "",
                VisitDate = v.VisitDate,
                Attended = v.Attended
            }).ToList();
        return Ok(dto);
    }

    /// <summary>Добавление клиента. Доступно администратору.</summary>
    [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<ClientDto>> CreateClient(ClientSaveDto dto)
    {
        var error = await Validate(dto, null);
        if (error != null) return BadRequest(new { error });

        var client = new Client
        {
            LastName = dto.LastName.Trim(),
            FirstName = dto.FirstName.Trim(),
            MiddleName = dto.MiddleName?.Trim(),
            Phone = dto.Phone.Trim(),
            BirthDate = dto.BirthDate.Date,
            Email = dto.Email?.Trim(),
            RegistrationDate = DateTime.Today
        };
        _db.Clients.Add(client);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetClient), new { id = client.ClientID }, ToDto(client, DateTime.Today));
    }

    /// <summary>Изменение данных клиента. Доступно администратору.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> UpdateClient(int id, ClientSaveDto dto)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client == null) return NotFound(new { error = "Клиент не найден" });

        var error = await Validate(dto, id);
        if (error != null) return BadRequest(new { error });

        client.LastName = dto.LastName.Trim();
        client.FirstName = dto.FirstName.Trim();
        client.MiddleName = dto.MiddleName?.Trim();
        client.Phone = dto.Phone.Trim();
        client.BirthDate = dto.BirthDate.Date;
        client.Email = dto.Email?.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удаление клиента. Доступно администратору.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> DeleteClient(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client == null) return NotFound(new { error = "Клиент не найден" });
        if (await _db.Memberships.AnyAsync(m => m.ClientID == id) || await _db.Visits.AnyAsync(v => v.ClientID == id))
            return Conflict(new { error = "У клиента есть абонементы или посещения" });

        _db.Clients.Remove(client);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string?> Validate(ClientSaveDto dto, int? id)
    {
        if (string.IsNullOrWhiteSpace(dto.LastName) || string.IsNullOrWhiteSpace(dto.FirstName))
            return "Фамилия и имя обязательны";
        if (!Validation.IsPhone(dto.Phone))
            return "Телефон должен быть в формате +7 и 10 цифр";
        if (!Validation.IsEmail(dto.Email))
            return "Некорректный адрес электронной почты";
        if (dto.BirthDate >= DateTime.Today || dto.BirthDate.Year < 1900)
            return "Некорректная дата рождения";
        if (await _db.Clients.AnyAsync(c => c.Phone == dto.Phone.Trim() && c.ClientID != id))
            return "Клиент с таким телефоном уже существует";
        return null;
    }

    private static ClientDto ToDto(Client c, DateTime today)
    {
        var current = c.Memberships.Where(m => m.StartDate <= today && m.EndDate >= today)
            .OrderByDescending(m => m.EndDate).FirstOrDefault();
        return new ClientDto
        {
            ClientID = c.ClientID,
            FullName = FullName(c.LastName, c.FirstName, c.MiddleName),
            Phone = c.Phone,
            BirthDate = c.BirthDate,
            Email = c.Email,
            CurrentMembership = current?.Type?.Name,
            MembershipEnd = current?.EndDate,
            VisitsLeft = current?.VisitsLeft
        };
    }

    internal static string FullName(string last, string first, string? middle) =>
        $"{last} {first} {middle}".Trim();
}

internal static class MembershipMapper
{
    public static MembershipDto Map(Membership m, DateTime today) => new()
    {
        MembershipID = m.MembershipID,
        ClientID = m.ClientID,
        ClientName = m.Client == null ? "" : ClientsController.FullName(m.Client.LastName, m.Client.FirstName, m.Client.MiddleName),
        TypeID = m.TypeID,
        TypeName = m.Type?.Name ?? "",
        StartDate = m.StartDate,
        EndDate = m.EndDate,
        VisitsLeft = m.VisitsLeft,
        Amount = m.Amount,
        Status = m.StartDate > today ? "Не начался" : m.EndDate < today ? "Истек" : "Действует"
    };
}
