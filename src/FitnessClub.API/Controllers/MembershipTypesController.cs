using FitnessClub.API.Data;
using FitnessClub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Справочник видов абонементов.</summary>
[ApiController]
[Authorize]
[Route("api/membership-types")]
public class MembershipTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MembershipTypesController(AppDbContext db) => _db = db;

    /// <summary>Список видов абонементов.</summary>
    [HttpGet]
    public async Task<ActionResult<List<MembershipTypeDto>>> Get()
    {
        var items = await _db.MembershipTypes.AsNoTracking().OrderBy(t => t.Price).ToListAsync();
        return Ok(items.Select(t => new MembershipTypeDto(t.TypeID, t.Name, t.DurationDays,
            t.VisitsCount, t.Price, t.Description)).ToList());
    }
}
