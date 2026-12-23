using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class AnimalService(AppDbContext db)
{
    private static readonly string[] AllowedStatuses =
        ["на лечении", "готов к усыновлению", "усыновлен"];

    private static AnimalResponse Map(Animal a) => new(
        a.Id, a.Name, a.Species,
        a.BirthDay.HasValue ? DateOnly.FromDateTime(a.BirthDay.Value) : null,
        a.SpecialMark,
        DateOnly.FromDateTime(a.AdmissionDate),
        a.Status);

    public async Task<ServiceResult<IEnumerable<AnimalResponse>>> GetAllAsync(
        string? species, string? status, string? search, CancellationToken ct)
    {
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

        var animals = await query.OrderBy(a => a.Id).ToListAsync(ct);
        return ServiceResult<IEnumerable<AnimalResponse>>.Ok(animals.Select(Map).ToList());
    }

    public async Task<ServiceResult<AnimalResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var a = await db.Animals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return a is null
            ? ServiceResult<AnimalResponse>.NotFound()
            : ServiceResult<AnimalResponse>.Ok(Map(a));
    }

    public async Task<ServiceResult<AnimalResponse>> CreateAsync(
        AnimalRequest req, CancellationToken ct)
    {
        if (!AllowedStatuses.Contains(req.Status))
            return ServiceResult<AnimalResponse>.BadRequest(
                $"Недопустимый статус. Допустимо: {string.Join(", ", AllowedStatuses)}");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var animal = new Animal
            {
                Name = req.Name.Trim(),
                Species = req.Species.Trim(),
                BirthDay = req.BirthDay?.ToDateTime(TimeOnly.MinValue),
                SpecialMark = req.SpecialMark,
                AdmissionDate = req.AdmissionDate.ToDateTime(TimeOnly.MinValue),
                Status = req.Status
            };

            db.Animals.Add(animal);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AnimalResponse>.Created(Map(animal));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<AnimalResponse>> UpdateAsync(
        int id, AnimalRequest req, CancellationToken ct)
    {
        if (!AllowedStatuses.Contains(req.Status))
            return ServiceResult<AnimalResponse>.BadRequest(
                $"Недопустимый статус. Допустимо: {string.Join(", ", AllowedStatuses)}");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var animal = await db.Animals.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (animal is null)
                return ServiceResult<AnimalResponse>.NotFound();

            animal.Name = req.Name.Trim();
            animal.Species = req.Species.Trim();
            animal.BirthDay = req.BirthDay?.ToDateTime(TimeOnly.MinValue);
            animal.SpecialMark = req.SpecialMark;
            animal.AdmissionDate = req.AdmissionDate.ToDateTime(TimeOnly.MinValue);
            animal.Status = req.Status;

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AnimalResponse>.Ok(Map(animal));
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
            var animal = await db.Animals.FindAsync([id], ct);
            if (animal is null)
                return ServiceResult<bool>.NotFound();

            var hasRelated =
                await db.MedicalRecords.AnyAsync(m => m.AnimalId == id, ct) ||
                await db.CareRecords.AnyAsync(c => c.AnimalId == id, ct) ||
                await db.AdoptionApplications.AnyAsync(a => a.AnimalId == id, ct);

            if (hasRelated)
                return ServiceResult<bool>.Conflict("Нельзя удалить животное: есть связанные записи");

            db.Animals.Remove(animal);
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