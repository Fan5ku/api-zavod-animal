using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class MedicalRecordService(AppDbContext db)
{
    private static readonly string[] AllowedHealth = ["здоров", "не здоров"];

    private static MedicalRecordResponse Map(MedicalRecord m) => new(
        m.Id, DateOnly.FromDateTime(m.ExamDate), m.Diagnosis, m.Treatment,
        m.Vaccination, m.HealthStatus, m.AnimalId, m.EmployeeId);

    public async Task<ServiceResult<IEnumerable<MedicalRecordResponse>>> GetAllAsync(
        int? animalId, string? healthStatus, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<MedicalRecordResponse>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.MedicalRecords.AsNoTracking().AsQueryable();

        if (animalId.HasValue)
            query = query.Where(m => m.AnimalId == animalId.Value);
        if (!string.IsNullOrWhiteSpace(healthStatus))
            query = query.Where(m => m.HealthStatus == healthStatus.Trim());
        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(m => m.ExamDate >= fromDt);
        }
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(m => m.ExamDate <= toDt);
        }

        var list = await query.OrderByDescending(m => m.ExamDate).ToListAsync(ct);
        return ServiceResult<IEnumerable<MedicalRecordResponse>>.Ok(list.Select(Map).ToList());
    }

    public async Task<ServiceResult<MedicalRecordResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var m = await db.MedicalRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return m is null
            ? ServiceResult<MedicalRecordResponse>.NotFound()
            : ServiceResult<MedicalRecordResponse>.Ok(Map(m));
    }

    public async Task<ServiceResult<MedicalRecordResponse>> CreateAsync(
        MedicalRecordRequest req, CurrentUser current, CancellationToken ct)
    {
        if (!AllowedHealth.Contains(req.HealthStatus))
            return ServiceResult<MedicalRecordResponse>.BadRequest("Недопустимый healthStatus");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
                return ServiceResult<MedicalRecordResponse>.NotFound(
                    $"Животное с ID {req.AnimalId} не найдено");

            int employeeId;
            if (current.IsEmployee)
            {
                employeeId = current.Id;
            }
            else
            {
                employeeId = req.EmployeeId;
                var emp = await db.Users.Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == employeeId, ct);
                if (emp is null || !(emp.RoleId is 1 or 2))
                    return ServiceResult<MedicalRecordResponse>.BadRequest(
                        "employeeId должен быть администратором или сотрудником");
            }

            var m = new MedicalRecord
            {
                ExamDate = req.ExamDate.ToDateTime(TimeOnly.MinValue),
                Diagnosis = req.Diagnosis.Trim(),
                Treatment = req.Treatment.Trim(),
                Vaccination = req.Vaccination,
                HealthStatus = req.HealthStatus,
                AnimalId = req.AnimalId,
                EmployeeId = employeeId
            };

            db.MedicalRecords.Add(m);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<MedicalRecordResponse>.Created(Map(m));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<MedicalRecordResponse>> UpdateAsync(
        int id, MedicalRecordRequest req, CurrentUser current, CancellationToken ct)
    {
        if (!AllowedHealth.Contains(req.HealthStatus))
            return ServiceResult<MedicalRecordResponse>.BadRequest("Недопустимый healthStatus");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var m = await db.MedicalRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (m is null)
                return ServiceResult<MedicalRecordResponse>.NotFound();

            if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
                return ServiceResult<MedicalRecordResponse>.NotFound(
                    $"Животное с ID {req.AnimalId} не найдено");

            int employeeId;
            if (current.IsEmployee)
            {
                employeeId = current.Id;
            }
            else
            {
                employeeId = req.EmployeeId;
                var emp = await db.Users.FirstOrDefaultAsync(u => u.Id == employeeId, ct);
                if (emp is null || !(emp.RoleId is 1 or 2))
                    return ServiceResult<MedicalRecordResponse>.BadRequest(
                        "employeeId должен быть администратором или сотрудником");
            }

            m.ExamDate = req.ExamDate.ToDateTime(TimeOnly.MinValue);
            m.Diagnosis = req.Diagnosis.Trim();
            m.Treatment = req.Treatment.Trim();
            m.Vaccination = req.Vaccination;
            m.HealthStatus = req.HealthStatus;
            m.AnimalId = req.AnimalId;
            m.EmployeeId = employeeId;

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<MedicalRecordResponse>.Ok(Map(m));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var m = await db.MedicalRecords.FindAsync([id], ct);
            if (m is null)
                return ServiceResult<bool>.NotFound();

            db.MedicalRecords.Remove(m);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<bool>.NoContent();
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}