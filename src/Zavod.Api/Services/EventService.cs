using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class EventService(AppDbContext db)
{
    private static EventResponse Map(Event e) => new(
        e.Id, e.Name, DateOnly.FromDateTime(e.Date),
        e.Description, e.Notes, e.VolonterId);

    private async Task<bool> IsVolunteerAsync(int userId, CancellationToken ct)
    {
        var u = await db.Users.Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is not null &&
               (u.RoleId == 3 || (u.Role != null && u.Role.RoleName.Trim().ToLower() == "волонтер"));
    }

    public async Task<ServiceResult<IEnumerable<EventResponse>>> GetAllAsync(
        DateOnly? from, DateOnly? to, int? volonterId, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<EventResponse>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.Events.AsNoTracking().AsQueryable();

        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.Date >= fromDt);
        }
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.Date <= toDt);
        }
        if (volonterId.HasValue)
            query = query.Where(e => e.VolonterId == volonterId.Value);

        var list = await query.OrderBy(e => e.Date).ToListAsync(ct);
        return ServiceResult<IEnumerable<EventResponse>>.Ok(list.Select(Map).ToList());
    }

    public async Task<ServiceResult<EventResponse>> GetByIdAsync(int id, CancellationToken ct)
    {
        var e = await db.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return e is null
            ? ServiceResult<EventResponse>.NotFound()
            : ServiceResult<EventResponse>.Ok(Map(e));
    }

    public async Task<ServiceResult<EventResponse>> CreateAsync(
        EventRequest req, CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            int volonterId;
            if (current.IsVolunteer)
            {
                volonterId = current.Id;
            }
            else
            {
                volonterId = req.VolonterId;
                if (!await IsVolunteerAsync(volonterId, ct))
                    return ServiceResult<EventResponse>.BadRequest(
                        "volonterId должен быть пользователем с ролью волонтер");
            }

            var e = new Event
            {
                Name = req.Name.Trim(),
                Date = req.Date.ToDateTime(TimeOnly.MinValue),
                Description = req.Description,
                Notes = req.Notes,
                VolonterId = volonterId
            };

            db.Events.Add(e);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<EventResponse>.Created(Map(e));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<EventResponse>> UpdateAsync(
        int id, EventRequest req, CurrentUser current, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var e = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (e is null)
                return ServiceResult<EventResponse>.NotFound();

            int volonterId;
            if (current.IsVolunteer)
            {
                if (e.VolonterId != current.Id)
                    return ServiceResult<EventResponse>.Forbidden(
                        "Волонтер может изменять только свои мероприятия");
                volonterId = current.Id;
            }
            else
            {
                volonterId = req.VolonterId;
                if (!await IsVolunteerAsync(volonterId, ct))
                    return ServiceResult<EventResponse>.BadRequest(
                        "volonterId должен быть пользователем с ролью волонтер");
            }

            e.Name = req.Name.Trim();
            e.Date = req.Date.ToDateTime(TimeOnly.MinValue);
            e.Description = req.Description;
            e.Notes = req.Notes;
            e.VolonterId = volonterId;

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return ServiceResult<EventResponse>.Ok(Map(e));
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
            var e = await db.Events.FindAsync([id], ct);
            if (e is null)
                return ServiceResult<bool>.NotFound();

            db.Events.Remove(e);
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