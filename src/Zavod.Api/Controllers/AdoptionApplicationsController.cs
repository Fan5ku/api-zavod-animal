using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/adoption-applications")]
public class AdoptionApplicationsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AdoptionApplicationResponse>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] int? animalId,
        [FromQuery] int? visitorId,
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

        var query = db.AdoptionApplications.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status.Trim());
        if (animalId.HasValue)
            query = query.Where(a => a.AnimalId == animalId.Value);
        if (visitorId.HasValue)
            query = query.Where(a => a.VisitorId == visitorId.Value);
        if (from.HasValue)
            query = query.Where(a => a.ApplicationDate >= from.Value);
        if (to.HasValue)
            query = query.Where(a => a.ApplicationDate <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.ApplicationDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdoptionApplicationResponse(
                a.Id, a.Status, a.ApplicationDate, a.Comment, a.MeetingDate,
                a.ContractNumber, a.ContractDate, a.AnimalId, a.EmployeeId, a.VisitorId))
            .ToListAsync(ct);

        return Ok(new PagedResult<AdoptionApplicationResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdoptionApplicationResponse>> GetById(int id, CancellationToken ct)
    {
        var a = await db.AdoptionApplications.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return NotFound();

        return Ok(new AdoptionApplicationResponse(
            a.Id, a.Status, a.ApplicationDate, a.Comment, a.MeetingDate,
            a.ContractNumber, a.ContractDate, a.AnimalId, a.EmployeeId, a.VisitorId));
    }

    [HttpPost]
    public async Task<ActionResult<AdoptionApplicationResponse>> Create(
        [FromBody] AdoptionApplicationCreateRequest req, CancellationToken ct)
    {
        var animal = await db.Animals.FirstOrDefaultAsync(a => a.Id == req.AnimalId, ct);
        if (animal is null)
            return NotFound($"Животное с ID {req.AnimalId} не найдено");

        if (animal.Status != "готов к усыновлению")
            return Conflict($"Животное в статусе '{animal.Status}' нельзя усыновить");

        if (await db.AdoptionApplications.AnyAsync(a =>
                a.AnimalId == req.AnimalId &&
                (a.Status == "на рассмотрении" || a.Status == "одобрено"), ct))
            return Conflict("У этого животного уже есть активная заявка");

        if (!req.VisitorId.HasValue)
            return BadRequest("Не указан visitorId");

        if (!await db.Users.AnyAsync(u => u.Id == req.VisitorId.Value, ct))
            return NotFound($"Посетитель с ID {req.VisitorId} не найден");

        var app = new AdoptionApplication
        {
            Status = "на рассмотрении",
            ApplicationDate = req.ApplicationDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Comment = req.Comment,
            AnimalId = req.AnimalId,
            VisitorId = req.VisitorId.Value
        };

        db.AdoptionApplications.Add(app);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = app.Id },
            new AdoptionApplicationResponse(
                app.Id, app.Status, app.ApplicationDate, app.Comment, app.MeetingDate,
                app.ContractNumber, app.ContractDate, app.AnimalId, app.EmployeeId, app.VisitorId));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdoptionApplicationResponse>> Update(
        int id, [FromBody] AdoptionApplicationUpdateRequest req, CancellationToken ct)
    {
        var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return NotFound();

        if (app.Status is "одобрено" or "отказано")
            return Conflict("Нельзя изменять закрытую заявку");

        app.Comment = req.Comment ?? app.Comment;
        app.MeetingDate = req.MeetingDate ?? app.MeetingDate;

        await db.SaveChangesAsync(ct);

        return Ok(new AdoptionApplicationResponse(
            app.Id, app.Status, app.ApplicationDate, app.Comment, app.MeetingDate,
            app.ContractNumber, app.ContractDate, app.AnimalId, app.EmployeeId, app.VisitorId));
    }

    [HttpPost("{id:int}/schedule-meeting")]
    public async Task<ActionResult<AdoptionApplicationResponse>> ScheduleMeeting(
        int id, [FromBody] ScheduleMeetingRequest req, CancellationToken ct)
    {
        var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return NotFound();

        if (app.Status is "одобрено" or "отказано")
            return Conflict("Заявка уже закрыта");

        if (req.MeetingDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest("Дата встречи не может быть в прошлом");

        app.MeetingDate = req.MeetingDate;
        app.Status = "на рассмотрении";

        await db.SaveChangesAsync(ct);

        return Ok(new AdoptionApplicationResponse(
            app.Id, app.Status, app.ApplicationDate, app.Comment, app.MeetingDate,
            app.ContractNumber, app.ContractDate, app.AnimalId, app.EmployeeId, app.VisitorId));
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(
        int id, [FromBody] ApproveApplicationRequest req, CancellationToken ct)
    {
        var app = await db.AdoptionApplications
            .Include(a => a.Animal)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return NotFound();

        if (app.Status is "одобрено" or "отказано")
            return Conflict("Заявка уже обработана");

        if (app.Animal is null)
            return NotFound("Животное по заявке не найдено");

        if (app.Animal.Status == "усыновлен")
            return Conflict("Животное уже усыновлено");

        if (await db.AdoptionApplications.AnyAsync(a =>
                a.Id != id && a.ContractNumber == req.ContractNumber, ct))
            return Conflict("Номер договора уже используется");

        app.Status = "одобрено";
        app.ContractNumber = req.ContractNumber.Trim();
        app.ContractDate = req.ContractDate;
        app.EmployeeId = req.EmployeeId ?? app.EmployeeId;
        app.Animal.Status = "усыновлен";

        var otherActive = await db.AdoptionApplications
            .Where(a => a.Id != id && a.AnimalId == app.AnimalId && a.Status == "на рассмотрении")
            .ToListAsync(ct);

        foreach (var other in otherActive)
            other.Status = "отказано";

        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            id = app.Id,
            status = app.Status,
            contractNumber = app.ContractNumber,
            contractDate = app.ContractDate,
            animalId = app.AnimalId,
            animalStatus = app.Animal.Status
        });
    }

    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<AdoptionApplicationResponse>> Reject(
        int id, [FromBody] RejectApplicationRequest req, CancellationToken ct)
    {
        var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return NotFound();

        if (app.Status is "одобрено" or "отказано")
            return Conflict("Заявка уже обработана");

        app.Status = "отказано";
        if (!string.IsNullOrWhiteSpace(req.Reason))
            app.Comment = string.IsNullOrWhiteSpace(app.Comment)
                ? req.Reason.Trim()
                : $"{app.Comment} | Отказ: {req.Reason.Trim()}";

        await db.SaveChangesAsync(ct);

        return Ok(new AdoptionApplicationResponse(
            app.Id, app.Status, app.ApplicationDate, app.Comment, app.MeetingDate,
            app.ContractNumber, app.ContractDate, app.AnimalId, app.EmployeeId, app.VisitorId));
    }
}