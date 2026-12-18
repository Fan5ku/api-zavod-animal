using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<EventResponse>>> GetAll(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] int? volonterId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var query = db.Events.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(e => e.Date >= from.Value);
        if (to.HasValue) query = query.Where(e => e.Date <= to.Value);
        if (volonterId.HasValue) query = query.Where(e => e.VolonterId == volonterId.Value);

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(e => e.Date)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new EventResponse(
                e.Id, e.Name, e.Date, e.Description, e.Notes, e.VolonterId))
            .ToListAsync(ct);

        return Ok(new PagedResult<EventResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventResponse>> GetById(int id, CancellationToken ct)
    {
        var e = await db.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return NotFound();
        return Ok(new EventResponse(e.Id, e.Name, e.Date, e.Description, e.Notes, e.VolonterId));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Employee,Volunteer")]
    public async Task<ActionResult<EventResponse>> Create([FromBody] EventRequest req, CancellationToken ct)
    {
        if (!await db.Users.AnyAsync(u => u.Id == req.VolonterId, ct))
            return NotFound($"Волонтер с ID {req.VolonterId} не найден");

        var e = new Event
        {
            Name = req.Name.Trim(),
            Date = req.Date,
            Description = req.Description,
            Notes = req.Notes,
            VolonterId = req.VolonterId
        };
        db.Events.Add(e);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = e.Id },
            new EventResponse(e.Id, e.Name, e.Date, e.Description, e.Notes, e.VolonterId));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee,Volunteer")]
    public async Task<ActionResult<EventResponse>> Update(
        int id, [FromBody] EventRequest req, CancellationToken ct)
    {
        var e = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return NotFound();
        if (!await db.Users.AnyAsync(u => u.Id == req.VolonterId, ct))
            return NotFound($"Волонтер с ID {req.VolonterId} не найден");

        e.Name = req.Name.Trim();
        e.Date = req.Date;
        e.Description = req.Description;
        e.Notes = req.Notes;
        e.VolonterId = req.VolonterId;
        await db.SaveChangesAsync(ct);

        return Ok(new EventResponse(e.Id, e.Name, e.Date, e.Description, e.Notes, e.VolonterId));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var e = await db.Events.FindAsync([id], ct);
        if (e is null) return NotFound();
        db.Events.Remove(e);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}