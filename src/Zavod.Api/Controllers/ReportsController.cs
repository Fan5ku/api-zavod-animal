using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("adoption-stats")]
    public async Task<ActionResult<AdoptionStatsResponse>> AdoptionStats(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        if (from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var apps = await db.AdoptionApplications.AsNoTracking()
            .Where(a => a.ApplicationDate >= from && a.ApplicationDate <= to)
            .ToListAsync(ct);

        var total = apps.Count;
        var approved = apps.Count(a => a.Status == "одобрено");
        var rejected = apps.Count(a => a.Status == "отказано");

        var byStatus = apps
            .GroupBy(a => a.Status)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .OrderBy(x => x.Status)
            .ToList();

        var decisionDays = apps
            .Where(a => a.ContractDate.HasValue)
            .Select(a => (a.ContractDate!.Value.DayNumber - a.ApplicationDate.DayNumber))
            .ToList();

        var avgDays = decisionDays.Count == 0 ? 0 : decisionDays.Average();

        return Ok(new AdoptionStatsResponse(
            from, to, total, approved, rejected,
            total == 0 ? 0 : Math.Round(approved * 100.0 / total, 2),
            Math.Round(avgDays, 2),
            byStatus));
    }

    [HttpGet("animals-by-species-status")]
    public async Task<ActionResult<IEnumerable<AnimalSpeciesStatusItem>>> AnimalsBySpeciesStatus(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var query = db.Animals.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(a => a.AdmissionDate >= from.Value);
        if (to.HasValue) query = query.Where(a => a.AdmissionDate <= to.Value);

        var result = await query
            .GroupBy(a => new { a.Species, a.Status })
            .Select(g => new AnimalSpeciesStatusItem(g.Key.Species, g.Key.Status, g.Count()))
            .ToListAsync(ct);

        return Ok(result);
    }

    [HttpGet("volunteer-activity")]
    public async Task<ActionResult<IEnumerable<VolunteerActivityItem>>> VolunteerActivity(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] int limit = 10,
        CancellationToken ct = default)
    {
        if (from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");
        limit = Math.Clamp(limit, 1, 50);

        var careStats = await db.CareRecords.AsNoTracking()
            .Where(c => c.CareDate >= from && c.CareDate <= to)
            .GroupBy(c => c.VolonterId)
            .Select(g => new
            {
                VolonterId = g.Key,
                Count = g.Count(),
                LastCare = g.Max(c => c.CareDate)
            })
            .ToListAsync(ct);

        var eventStats = await db.Events.AsNoTracking()
            .Where(e => e.Date >= from && e.Date <= to)
            .GroupBy(e => e.VolonterId)
            .Select(g => new
            {
                VolonterId = g.Key,
                Count = g.Count(),
                LastEvent = g.Max(e => e.Date)
            })
            .ToListAsync(ct);

        var userIds = careStats.Select(x => x.VolonterId)
            .Union(eventStats.Select(x => x.VolonterId))
            .ToList();

        var users = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

        var result = userIds.Select(id =>
        {
            var care = careStats.FirstOrDefault(x => x.VolonterId == id);
            var ev = eventStats.FirstOrDefault(x => x.VolonterId == id);

            DateOnly? last = null;
            if (care is not null) last = care.LastCare;
            if (ev is not null && (last is null || ev.LastEvent > last)) last = ev.LastEvent;

            return new VolunteerActivityItem(
                id,
                users.GetValueOrDefault(id),
                care?.Count ?? 0,
                ev?.Count ?? 0,
                last);
        })
        .OrderByDescending(x => x.CareRecordsCount + x.EventsCount)
        .Take(limit)
        .ToList();

        return Ok(result);
    }

    [HttpGet("medical-summary")]
    public async Task<ActionResult<IEnumerable<MedicalSummaryItem>>> MedicalSummary(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        if (from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var records = await db.MedicalRecords.AsNoTracking()
            .Where(m => m.ExamDate >= from && m.ExamDate <= to)
            .Select(m => new { m.ExamDate, m.HealthStatus })
            .ToListAsync(ct);

        var result = records
            .GroupBy(m => m.ExamDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new MedicalSummaryItem(
                g.Key,
                g.Count(),
                g.Count(x => x.HealthStatus == "здоров"),
                g.Count(x => x.HealthStatus != "здоров")))
            .ToList();

        return Ok(result);
    }
}