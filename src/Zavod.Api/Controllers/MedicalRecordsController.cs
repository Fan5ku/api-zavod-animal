using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/medical-records")]
public class MedicalRecordsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<MedicalRecordResponse>>> GetAll(
        [FromQuery] int? animalId,
        [FromQuery] string? healthStatus,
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

        var query = db.MedicalRecords.AsNoTracking().AsQueryable();

        if (animalId.HasValue)
            query = query.Where(m => m.AnimalId == animalId.Value);
        if (!string.IsNullOrWhiteSpace(healthStatus))
            query = query.Where(m => m.HealthStatus == healthStatus.Trim());
        if (from.HasValue)
            query = query.Where(m => m.ExamDate >= from.Value);
        if (to.HasValue)
            query = query.Where(m => m.ExamDate <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.ExamDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MedicalRecordResponse(
                m.Id, m.ExamDate, m.Diagnosis, m.Treatment,
                m.Vaccination, m.HealthStatus, m.AnimalId, m.EmployeeId))
            .ToListAsync(ct);

        return Ok(new PagedResult<MedicalRecordResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MedicalRecordResponse>> GetById(int id, CancellationToken ct)
    {
        var m = await db.MedicalRecords.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m is null) return NotFound();

        return Ok(new MedicalRecordResponse(
            m.Id, m.ExamDate, m.Diagnosis, m.Treatment,
            m.Vaccination, m.HealthStatus, m.AnimalId, m.EmployeeId));
    }

    [HttpPost]
    public async Task<ActionResult<MedicalRecordResponse>> Create(
        [FromBody] MedicalRecordRequest req, CancellationToken ct)
    {
        if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
            return NotFound($"Животное с ID {req.AnimalId} не найдено");
        if (!await db.Users.AnyAsync(u => u.Id == req.EmployeeId, ct))
            return NotFound($"Сотрудник с ID {req.EmployeeId} не найден");

        var m = new MedicalRecord
        {
            ExamDate = req.ExamDate,
            Diagnosis = req.Diagnosis.Trim(),
            Treatment = req.Treatment.Trim(),
            Vaccination = req.Vaccination,
            HealthStatus = req.HealthStatus,
            AnimalId = req.AnimalId,
            EmployeeId = req.EmployeeId
        };

        db.MedicalRecords.Add(m);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = m.Id },
            new MedicalRecordResponse(m.Id, m.ExamDate, m.Diagnosis, m.Treatment,
                m.Vaccination, m.HealthStatus, m.AnimalId, m.EmployeeId));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MedicalRecordResponse>> Update(
        int id, [FromBody] MedicalRecordRequest req, CancellationToken ct)
    {
        var m = await db.MedicalRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m is null) return NotFound();

        if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
            return NotFound($"Животное с ID {req.AnimalId} не найдено");
        if (!await db.Users.AnyAsync(u => u.Id == req.EmployeeId, ct))
            return NotFound($"Сотрудник с ID {req.EmployeeId} не найден");

        m.ExamDate = req.ExamDate;
        m.Diagnosis = req.Diagnosis.Trim();
        m.Treatment = req.Treatment.Trim();
        m.Vaccination = req.Vaccination;
        m.HealthStatus = req.HealthStatus;
        m.AnimalId = req.AnimalId;
        m.EmployeeId = req.EmployeeId;

        await db.SaveChangesAsync(ct);

        return Ok(new MedicalRecordResponse(m.Id, m.ExamDate, m.Diagnosis, m.Treatment,
            m.Vaccination, m.HealthStatus, m.AnimalId, m.EmployeeId));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var m = await db.MedicalRecords.FindAsync([id], ct);
        if (m is null) return NotFound();

        db.MedicalRecords.Remove(m);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}