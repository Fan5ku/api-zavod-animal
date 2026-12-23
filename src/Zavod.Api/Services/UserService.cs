using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class UserService(AppDbContext db)
{
    private static readonly PasswordHasher<User> Hasher = new();

    private static string MapRole(User u)
        => JwtTokenService.MapRoleToApi(u.Role?.RoleName, u.RoleId);

    public async Task<ServiceResult<IEnumerable<UserResponse>>> GetAllAsync(
        int? roleId, string? search, CancellationToken ct)
    {
        var query = db.Users.Include(u => u.Role).AsNoTracking().AsQueryable();

        if (roleId.HasValue)
            query = query.Where(u => u.RoleId == roleId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u =>
                u.Login.ToLower().Contains(s) ||
                u.Email.ToLower().Contains(s) ||
                u.FullName.ToLower().Contains(s));
        }

        var rows = await query.OrderBy(u => u.Id).ToListAsync(ct);

        var result = rows.Select(u => new UserResponse(
            u.Id, u.Login, u.Email, u.FullName, u.Phone,
            u.CreatedAt, u.RoleId, MapRole(u))).ToList();

        return ServiceResult<IEnumerable<UserResponse>>.Ok(result);
    }

    public async Task<ServiceResult<UserResponse>> GetByIdAsync(
        int id, CurrentUser current, CancellationToken ct)
    {
        if (!current.IsAdmin && !current.IsEmployee && current.Id != id)
            return ServiceResult<UserResponse>.Forbidden();

        var u = await db.Users.Include(x => x.Role).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (u is null)
            return ServiceResult<UserResponse>.NotFound();

        return ServiceResult<UserResponse>.Ok(new UserResponse(
            u.Id, u.Login, u.Email, u.FullName, u.Phone,
            u.CreatedAt, u.RoleId, MapRole(u)));
    }

    public async Task<ServiceResult<UserResponse>> CreateAsync(
        UserCreateRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if (!await db.Roles.AnyAsync(r => r.Id == req.RoleId, ct))
                return ServiceResult<UserResponse>.BadRequest($"Роль с ID {req.RoleId} не найдена");

            var login = req.Login.Trim();
            var email = req.Email.Trim().ToLower();

            if (await db.Users.AnyAsync(u => u.Login == login, ct))
                return ServiceResult<UserResponse>.Conflict("Логин уже занят");

            if (await db.Users.AnyAsync(u => u.Email == email, ct))
                return ServiceResult<UserResponse>.Conflict("Email уже занят");

            var user = new User
            {
                Login = login,
                Email = email,
                FullName = req.FullName.Trim(),
                Phone = req.Phone,
                CreatedAt = DateTime.UtcNow,
                RoleId = req.RoleId
            };
            user.PasswordHash = Hasher.HashPassword(user, req.Password);

            db.Users.Add(user);
            await db.SaveChangesAsync(ct);

            var role = await db.Roles.AsNoTracking()
                .FirstAsync(r => r.Id == user.RoleId, ct);

            await tx.CommitAsync(ct);

            return ServiceResult<UserResponse>.Created(new UserResponse(
                user.Id, user.Login, user.Email, user.FullName, user.Phone,
                user.CreatedAt, user.RoleId,
                JwtTokenService.MapRoleToApi(role.RoleName, role.Id)));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<UserResponse>> UpdateAsync(
        int id, UserUpdateRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var user = await db.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id, ct);

            if (user is null)
                return ServiceResult<UserResponse>.NotFound();

            var email = req.Email.Trim().ToLower();
            if (await db.Users.AnyAsync(u => u.Id != id && u.Email == email, ct))
                return ServiceResult<UserResponse>.Conflict("Email уже занят");

            if (!await db.Roles.AnyAsync(r => r.Id == req.RoleId, ct))
                return ServiceResult<UserResponse>.BadRequest($"Роль с ID {req.RoleId} не найдена");

            user.Email = email;
            user.FullName = req.FullName.Trim();
            user.Phone = req.Phone;
            user.RoleId = req.RoleId;

            if (!string.IsNullOrWhiteSpace(req.Password))
                user.PasswordHash = Hasher.HashPassword(user, req.Password);

            await db.SaveChangesAsync(ct);

            var role = await db.Roles.AsNoTracking()
                .FirstAsync(r => r.Id == user.RoleId, ct);

            await tx.CommitAsync(ct);

            return ServiceResult<UserResponse>.Ok(new UserResponse(
                user.Id, user.Login, user.Email, user.FullName, user.Phone,
                user.CreatedAt, user.RoleId,
                JwtTokenService.MapRoleToApi(role.RoleName, role.Id)));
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
            var user = await db.Users.FindAsync([id], ct);
            if (user is null)
                return ServiceResult<bool>.NotFound();

            var hasRelated =
                await db.MedicalRecords.AnyAsync(m => m.EmployeeId == id, ct) ||
                await db.CareRecords.AnyAsync(c => c.VolonterId == id, ct) ||
                await db.AdoptionApplications.AnyAsync(a => a.EmployeeId == id || a.VisitorId == id, ct) ||
                await db.Events.AnyAsync(e => e.VolonterId == id, ct) ||
                await db.UserActionHistories.AnyAsync(h => h.AdminId == id, ct);

            if (hasRelated)
                return ServiceResult<bool>.Conflict("Нельзя удалить пользователя: есть связанные записи");

            db.Users.Remove(user);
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