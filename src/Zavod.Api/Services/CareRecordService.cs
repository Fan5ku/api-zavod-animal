using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class CareRecordService(AppDbContext db)
{
    private static CareRecordResponse Map(CareRecord c) => new(
        c.Id, DateOnly.FromDateTime(c.CareDate), c.CareType, c.Notes,
        c.AnimalId, c.VolonterId);

    private async Task<bool> IsVolunteerAsync(int userId, CancellationToken ct)
    {
        var u = await db.Users.Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is not null &&
               (u.RoleId == 3 || (u.Role != null && u.Role.RoleName.Trim().ToLower() == "волонтер"));
    }

    public async Task<ServiceResult<IEnumerable<CareRecordResponse>>> GetAllAsync(
        int? animalId, int? volonterId, string? careType,
        DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<CareRecordResponse>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.CareRecords.AsNoTracking().AsQueryable();

        if (animalId.HasValue)
            query = query.Where(c => c.AnimalId == animalId.Value);
        if (volonterId.HasValue)
            query = query.Where(c => c.VolonterId == volonterId.Value);
        if (!string.IsNullOrWhiteSpace(careType))
            query = query.Where(c => c.CareType == careType.Trim());
        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(c => c.CareDate >= fromDt);
        }
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(c => c.CareDate <= toDt);
        }

        var list = await query.OrderByDescending(c => c.CareDate).ToListAsync(ct);
        return ServiceResult<IEnumerable<CareRecordResponse>>.Ok(list.Select(Map).ToList());
    }

    public async Task<ServiceResult<CareRecordResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var c = await db.CareRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return c is null
            ? ServiceResult<CareRecordResponse>.NotFound()
            : ServiceResult<CareRecordResponse>.Ok(Map(c));
    }

    public async Task<ServiceResult<CareRecordResponse>> CreateAsync(
        CareRecordRequest req, CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
                return ServiceResult<CareRecordResponse>.NotFound(
                    $"Животное с ID {req.AnimalId} не найдено");

            int volonterId;
            if (current.IsVolunteer)
            {
                volonterId = current.Id;
            }
            else
            {
                volonterId = req.VolonterId;
                if (!await IsVolunteerAsync(volonterId, ct))
                    return ServiceResult<CareRecordResponse>.BadRequest(
                        "volonterId должен быть пользователем с ролью волонтер");
            }

            var c = new CareRecord
            {
                CareDate = req.CareDate.ToDateTime(TimeOnly.MinValue),
                CareType = req.CareType.Trim(),
                Notes = req.Notes,
                AnimalId = req.AnimalId,
                VolonterId = volonterId
            };

            db.CareRecords.Add(c);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<CareRecordResponse>.Created(Map(c));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<CareRecordResponse>> UpdateAsync(
        int id, CareRecordRequest req, CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var c = await db.CareRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (c is null)
                return ServiceResult<CareRecordResponse>.NotFound();

            if (!await db.Animals.AnyAsync(a => a.Id == req.AnimalId, ct))
                return ServiceResult<CareRecordResponse>.NotFound(
                    $"Животное с ID {req.AnimalId} не найдено");

            int volonterId;
            if (current.IsVolunteer)
            {
                if (c.VolonterId != current.Id)
                    return ServiceResult<CareRecordResponse>.Forbidden(
                        "Волонтер может изменять только свои записи ухода");
                volonterId = current.Id;
            }
            else
            {
                volonterId = req.VolonterId;
                if (!await IsVolunteerAsync(volonterId, ct))
                    return ServiceResult<CareRecordResponse>.BadRequest(
                        "volonterId должен быть пользователем с ролью волонтер");
            }

            c.CareDate = req.CareDate.ToDateTime(TimeOnly.MinValue);
            c.CareType = req.CareType.Trim();
            c.Notes = req.Notes;
            c.AnimalId = req.AnimalId;
            c.VolonterId = volonterId;

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<CareRecordResponse>.Ok(Map(c));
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
            var c = await db.CareRecords.FindAsync([id], ct);
            if (c is null)
                return ServiceResult<bool>.NotFound();

            db.CareRecords.Remove(c);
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