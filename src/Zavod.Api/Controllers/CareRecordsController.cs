using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/care-records")]
public class CareRecordsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<CareRecordResponse>>> GetAll(
        [FromQuery] int? animalId,
        [FromQuery] int? volonterId,
        [FromQuery] string? careType,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var query = db.CareRecords.AsNoTracking().AsQueryable();

        if (animalId.HasValue) query = query.Where(c => c.AnimalId == animalId.Value);
        if (volonterId.HasValue) query = query.Where(c => c.VolonterId == volonterId.Value);
        if (!string.IsNullOrWhiteSpace(careType))
            query = query.Where(c => c.CareType == careType.Trim());
        if (from.HasValue) query = query.Where(c => c.CareDate >= from.Value);
        if (to.HasValue) query = query.Where(c => c.CareDate <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.CareDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CareRecordResponse(
                c.Id, c.CareDate, c.CareType, c.Notes, c.AnimalId, c.VolonterId))
            .ToListAsync(ct);

        return Ok(new PagedResult<CareRecordResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CareRecordResponse>> GetById(int id, CancellationToken ct)
    {
        var c = await db.CareRecords.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return NotFound();

        return Ok(new CareRecordResponse(
            c.Id, c.CareDate, c.CareType, c.Notes, c.AnimalId, c.VolonterId));
    }

    [HttpPost]
    public async Task<ActionResult<CareRecordResponse>> Create(
        [FromBody] CareRecordRequest req, CancellationToken ct)
    {
        if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
            return NotFound($"Животное с ID {req.AnimalId} не найдено");
        if (!await db.Users.AnyAsync(u => u.Id == req.VolonterId, ct))
            return NotFound($"Волонтер с ID {req.VolonterId} не найден");

        var c = new CareRecord
        {
            CareDate = req.CareDate,
            CareType = req.CareType.Trim(),
            Notes = req.Notes,
            AnimalId = req.AnimalId,
            VolonterId = req.VolonterId
        };

        db.CareRecords.Add(c);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = c.Id },
            new CareRecordResponse(c.Id, c.CareDate, c.CareType, c.Notes,
                c.AnimalId, c.VolonterId));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CareRecordResponse>> Update(
        int id, [FromBody] CareRecordRequest req, CancellationToken ct)
    {
        var c = await db.CareRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return NotFound();

        if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
            return NotFound($"Животное с ID {req.AnimalId} не найдено");
        if (!await db.Users.AnyAsync(u => u.Id == req.VolonterId, ct))
            return NotFound($"Волонтер с ID {req.VolonterId} не найден");

        c.CareDate = req.CareDate;
        c.CareType = req.CareType.Trim();
        c.Notes = req.Notes;
        c.AnimalId = req.AnimalId;
        c.VolonterId = req.VolonterId;

        await db.SaveChangesAsync(ct);

        return Ok(new CareRecordResponse(c.Id, c.CareDate, c.CareType, c.Notes,
            c.AnimalId, c.VolonterId));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var c = await db.CareRecords.FindAsync([id], ct);
        if (c is null) return NotFound();

        db.CareRecords.Remove(c);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}