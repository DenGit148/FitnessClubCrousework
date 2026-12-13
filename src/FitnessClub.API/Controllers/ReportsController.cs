using FitnessClub.API.Data;
using FitnessClub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.API.Controllers;

/// <summary>Отчёты по работе фитнес-клуба.</summary>
[ApiController]
[Authorize]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db) => _db = db;

    /// <summary>Отчёт о посещаемости за период.</summary>
    [HttpGet("attendance")]
    public async Task<ActionResult<AttendanceReportDto>> Attendance([FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var start = (from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
        var end = (to ?? DateTime.Today).Date;
        if (start > end) return BadRequest(new { error = "Дата начала больше даты окончания" });

        var visits = await _db.Visits.AsNoTracking()
            .Include(v => v.Client).Include(v => v.Class).ThenInclude(c => c!.Trainer)
            .Where(v => v.VisitDate >= start && v.VisitDate <= end)
            .OrderBy(v => v.VisitDate).ThenBy(v => v.VisitID)
            .ToListAsync();

        var report = new AttendanceReportDto
        {
            From = start,
            To = end,
            TotalRecords = visits.Count,
            Attended = visits.Count(v => v.Attended),
            Missed = visits.Count(v => !v.Attended),
            UniqueClients = visits.Select(v => v.ClientID).Distinct().Count(),
            Items = visits.Select(v => new AttendanceRowDto
            {
                VisitID = v.VisitID,
                VisitDate = v.VisitDate,
                ClientName = $"{v.Client!.LastName} {v.Client.FirstName}".Trim(),
                ClassTitle = v.Class?.Title ?? "",
                TrainerName = v.Class?.Trainer == null ? "" :
                    $"{v.Class.Trainer.LastName} {v.Class.Trainer.FirstName}".Trim(),
                Attended = v.Attended
            }).ToList()
        };
        return Ok(report);
    }

    /// <summary>Абонементы, срок действия которых истекает в ближайшие дни.</summary>
    [HttpGet("expiring")]
    public async Task<ActionResult<List<ExpiringMembershipDto>>> Expiring([FromQuery] int days = 14)
    {
        if (days is < 1 or > 365) return BadRequest(new { error = "Период должен быть от 1 до 365 дней" });
        var today = DateTime.Today;
        var limit = today.AddDays(days);

        var items = await _db.Memberships.AsNoTracking()
            .Include(m => m.Client).Include(m => m.Type)
            .Where(m => m.EndDate >= today && m.EndDate <= limit)
            .OrderBy(m => m.EndDate)
            .ToListAsync();

        return Ok(items.Select(m => new ExpiringMembershipDto
        {
            MembershipID = m.MembershipID,
            ClientName = $"{m.Client!.LastName} {m.Client.FirstName}".Trim(),
            Phone = m.Client.Phone,
            TypeName = m.Type?.Name ?? "",
            EndDate = m.EndDate,
            DaysLeft = (m.EndDate - today).Days,
            VisitsLeft = m.VisitsLeft
        }).ToList());
    }
}
