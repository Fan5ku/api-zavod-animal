using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class AdoptionService(AppDbContext db)
{
    private static AdoptionApplicationResponse Map(AdoptionApplication a) => new(
        a.Id, a.Status,
        DateOnly.FromDateTime(a.ApplicationDate),
        a.Comment,
        a.MeetingDate.HasValue ? DateOnly.FromDateTime(a.MeetingDate.Value) : null,
        a.ContractNumber,
        a.ContractDate.HasValue ? DateOnly.FromDateTime(a.ContractDate.Value) : null,
        a.AnimalId, a.EmployeeId, a.VisitorId);

    private async Task<bool> IsVisitorAsync(int userId, CancellationToken ct)
    {
        var u = await db.Users.Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is not null &&
               (u.RoleId == 4 || (u.Role != null && u.Role.RoleName.Trim().ToLower() == "посетитель"));
    }

    private async Task<bool> IsEmployeeOrAdminAsync(int userId, CancellationToken ct)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is not null && (u.RoleId is 1 or 2);
    }

    public async Task<ServiceResult<IEnumerable<AdoptionApplicationResponse>>> GetAllAsync(
        string? status, int? animalId, int? visitorId,
        DateOnly? from, DateOnly? to,
        CurrentUser current, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<AdoptionApplicationResponse>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.AdoptionApplications.AsNoTracking().AsQueryable();

        if (current.IsVisitor)
            query = query.Where(a => a.VisitorId == current.Id);
        else if (visitorId.HasValue)
            query = query.Where(a => a.VisitorId == visitorId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(a => a.Status == status.Trim());
        if (animalId.HasValue)
            query = query.Where(a => a.AnimalId == animalId.Value);
        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.ApplicationDate >= fromDt);
        }
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.ApplicationDate <= toDt);
        }

        var list = await query.OrderByDescending(a => a.ApplicationDate).ToListAsync(ct);
        return ServiceResult<IEnumerable<AdoptionApplicationResponse>>.Ok(list.Select(Map).ToList());
    }

    public async Task<ServiceResult<AdoptionApplicationResponse>> GetByIdAsync(
        int id, CurrentUser current, CancellationToken ct)
    {
        var a = await db.AdoptionApplications.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (a is null)
            return ServiceResult<AdoptionApplicationResponse>.NotFound();

        if (current.IsVisitor && a.VisitorId != current.Id)
            return ServiceResult<AdoptionApplicationResponse>.Forbidden();

        return ServiceResult<AdoptionApplicationResponse>.Ok(Map(a));
    }

    public async Task<ServiceResult<AdoptionApplicationResponse>> CreateAsync(
        AdoptionApplicationCreateRequest req, CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            int visitorId;
            if (current.IsVisitor)
            {
                visitorId = current.Id;
            }
            else
            {
                if (!req.VisitorId.HasValue)
                    return ServiceResult<AdoptionApplicationResponse>.BadRequest("Не указан visitorId");
                visitorId = req.VisitorId.Value;
                if (!await IsVisitorAsync(visitorId, ct))
                    return ServiceResult<AdoptionApplicationResponse>.BadRequest(
                        "visitorId должен быть пользователем с ролью посетитель");
            }

            var animal = await db.Animals.FirstOrDefaultAsync(a => a.Id == req.AnimalId, ct);
            if (animal is null)
                return ServiceResult<AdoptionApplicationResponse>.NotFound(
                    $"Животное с ID {req.AnimalId} не найдено");

            if (animal.Status != "готов к усыновлению")
                return ServiceResult<AdoptionApplicationResponse>.Conflict(
                    $"Животное в статусе '{animal.Status}' нельзя усыновить");

            if (await db.AdoptionApplications.AnyAsync(a =>
                    a.AnimalId == req.AnimalId &&
                    (a.Status == "на рассмотрении" || a.Status == "одобрено"), ct))
                return ServiceResult<AdoptionApplicationResponse>.Conflict(
                    "У этого животного уже есть активная заявка");

            var app = new AdoptionApplication
            {
                Status = "на рассмотрении",
                ApplicationDate = req.ApplicationDate?.ToDateTime(TimeOnly.MinValue)
                                  ?? DateTime.UtcNow.Date,
                Comment = req.Comment,
                AnimalId = req.AnimalId,
                VisitorId = visitorId
            };

            db.AdoptionApplications.Add(app);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AdoptionApplicationResponse>.Created(Map(app));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<AdoptionApplicationResponse>> UpdateAsync(
        int id, AdoptionApplicationUpdateRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (app is null)
                return ServiceResult<AdoptionApplicationResponse>.NotFound();

            if (app.Status is "одобрено" or "отказано")
                return ServiceResult<AdoptionApplicationResponse>.Conflict("Нельзя изменять закрытую заявку");

            app.Comment = req.Comment ?? app.Comment;
            if (req.MeetingDate.HasValue)
                app.MeetingDate = req.MeetingDate.Value.ToDateTime(TimeOnly.MinValue);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AdoptionApplicationResponse>.Ok(Map(app));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<AdoptionApplicationResponse>> ScheduleMeetingAsync(
        int id, ScheduleMeetingRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (app is null)
                return ServiceResult<AdoptionApplicationResponse>.NotFound();

            if (app.Status is "одобрено" or "отказано")
                return ServiceResult<AdoptionApplicationResponse>.Conflict("Заявка уже закрыта");

            if (req.MeetingDate < DateOnly.FromDateTime(DateTime.UtcNow))
                return ServiceResult<AdoptionApplicationResponse>.BadRequest(
                    "Дата встречи не может быть в прошлом");

            app.MeetingDate = req.MeetingDate.ToDateTime(TimeOnly.MinValue);
            app.Status = "на рассмотрении";

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AdoptionApplicationResponse>.Ok(Map(app));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<object>> ApproveAsync(
        int id, ApproveApplicationRequest req,
        CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var app = await db.AdoptionApplications
                .Include(a => a.Animal)
                .FirstOrDefaultAsync(a => a.Id == id, ct);

            if (app is null)
                return ServiceResult<object>.NotFound();

            if (app.Status is "одобрено" or "отказано")
                return ServiceResult<object>.Conflict("Заявка уже обработана");

            if (app.Animal is null)
                return ServiceResult<object>.NotFound("Животное по заявке не найдено");

            if (app.Animal.Status == "усыновлен")
                return ServiceResult<object>.Conflict("Животное уже усыновлено");

            if (await db.AdoptionApplications.AnyAsync(a =>
                    a.Id != id && a.ContractNumber == req.ContractNumber, ct))
                return ServiceResult<object>.Conflict("Номер договора уже используется");

            int employeeId;
            if (current.IsEmployee)
            {
                employeeId = current.Id;
            }
            else
            {
                employeeId = req.EmployeeId ?? current.Id;
                if (!await IsEmployeeOrAdminAsync(employeeId, ct))
                    return ServiceResult<object>.BadRequest(
                        "employeeId должен быть администратором или сотрудником");
            }

            app.Status = "одобрено";
            app.ContractNumber = req.ContractNumber.Trim();
            app.ContractDate = req.ContractDate.ToDateTime(TimeOnly.MinValue);
            app.EmployeeId = employeeId;
            app.Animal.Status = "усыновлен";

            var otherActive = await db.AdoptionApplications
                .Where(a => a.Id != id && a.AnimalId == app.AnimalId && a.Status == "на рассмотрении")
                .ToListAsync(ct);

            foreach (var other in otherActive)
                other.Status = "отказано";

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<object>.Ok(new
            {
                id = app.Id,
                status = app.Status,
                contractNumber = app.ContractNumber,
                contractDate = DateOnly.FromDateTime(app.ContractDate.Value),
                animalId = app.AnimalId,
                animalStatus = app.Animal.Status
            });
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<AdoptionApplicationResponse>> RejectAsync(
        int id, RejectApplicationRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var app = await db.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (app is null)
                return ServiceResult<AdoptionApplicationResponse>.NotFound();

            if (app.Status is "одобрено" or "отказано")
                return ServiceResult<AdoptionApplicationResponse>.Conflict("Заявка уже обработана");

            app.Status = "отказано";
            if (!string.IsNullOrWhiteSpace(req.Reason))
            {
                app.Comment = string.IsNullOrWhiteSpace(app.Comment)
                    ? req.Reason.Trim()
                    : $"{app.Comment} | Отказ: {req.Reason.Trim()}";
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<AdoptionApplicationResponse>.Ok(Map(app));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}