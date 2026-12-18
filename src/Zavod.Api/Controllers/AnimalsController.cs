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
public class AnimalsController(AppDbContext db) : ControllerBase
{
    private static readonly string[] AllowedStatuses =
        ["на лечении", "готов к усыновлению", "усыновлен"];

    [HttpGet]
    public async Task<ActionResult<PagedResult<AnimalResponse>>> GetAll(
        [FromQuery] string? species, [FromQuery] string? status,
        [FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Animals.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(species))
            query = query.Where(a => a.Species == species.Trim());
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(a =>
                a.Name.ToLower().Contains(s) ||
                (a.SpecialMark != null && a.SpecialMark.ToLower().Contains(s)));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(a => a.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AnimalResponse(
                a.Id, a.Name, a.Species, a.BirthDay,
                a.SpecialMark, a.AdmissionDate, a.Status))
            .ToListAsync(ct);

        return Ok(new PagedResult<AnimalResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AnimalResponse>> GetById(int id, CancellationToken ct)
    {
        var a = await db.Animals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return NotFound();

        return Ok(new AnimalResponse(a.Id, a.Name, a.Species, a.BirthDay,
            a.SpecialMark, a.AdmissionDate, a.Status));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AnimalResponse>> Create([FromBody] AnimalRequest req, CancellationToken ct)
    {
        if (!AllowedStatuses.Contains(req.Status))
            return BadRequest($"Недопустимый статус. Допустимо: {string.Join(", ", AllowedStatuses)}");

        var a = new Animal
        {
            Name = req.Name.Trim(),
            Species = req.Species.Trim(),
            BirthDay = req.BirthDay,
            SpecialMark = req.SpecialMark,
            AdmissionDate = req.AdmissionDate,
            Status = req.Status
        };

        db.Animals.Add(a);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = a.Id },
            new AnimalResponse(a.Id, a.Name, a.Species, a.BirthDay,
                a.SpecialMark, a.AdmissionDate, a.Status));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AnimalResponse>> Update(
        int id, [FromBody] AnimalRequest req, CancellationToken ct)
    {
        if (!AllowedStatuses.Contains(req.Status))
            return BadRequest($"Недопустимый статус. Допустимо: {string.Join(", ", AllowedStatuses)}");

        var a = await db.Animals.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return NotFound();

        a.Name = req.Name.Trim();
        a.Species = req.Species.Trim();
        a.BirthDay = req.BirthDay;
        a.SpecialMark = req.SpecialMark;
        a.AdmissionDate = req.AdmissionDate;
        a.Status = req.Status;

        await db.SaveChangesAsync(ct);

        return Ok(new AnimalResponse(a.Id, a.Name, a.Species, a.BirthDay,
            a.SpecialMark, a.AdmissionDate, a.Status));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var a = await db.Animals.FindAsync([id], ct);
        if (a is null) return NotFound();

        try
        {
            db.Animals.Remove(a);
            await db.SaveChangesAsync(ct);
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Нельзя удалить животное: есть связанные записи");
        }
    }
}