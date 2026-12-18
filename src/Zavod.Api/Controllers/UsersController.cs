using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserResponse>>> GetAll(
        [FromQuery] int? roleId, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Users.Include(u => u.Role).AsNoTracking().AsQueryable();

        if (roleId.HasValue) query = query.Where(u => u.RoleId == roleId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u =>
                u.Login.ToLower().Contains(s) ||
                u.Email.ToLower().Contains(s) ||
                u.FullName.ToLower().Contains(s));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new UserResponse(
                u.Id, u.Login, u.Email, u.FullName, u.Phone,
                u.CreatedAt, u.RoleId, u.Role != null ? u.Role.RoleName : null))
            .ToListAsync(ct);

        return Ok(new PagedResult<UserResponse>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserResponse>> GetById(int id, CancellationToken ct)
    {
        var u = await db.Users.Include(x => x.Role).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (u is null) return NotFound();

        return Ok(new UserResponse(
            u.Id, u.Login, u.Email, u.FullName, u.Phone,
            u.CreatedAt, u.RoleId, u.Role?.RoleName));
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create([FromBody] UserCreateRequest req, CancellationToken ct)
    {
        if (!await db.Roles.AnyAsync(r => r.Id == req.RoleId, ct))
            return BadRequest($"Роль с ID {req.RoleId} не найдена");

        var login = req.Login.Trim();
        var email = req.Email.Trim().ToLower();

        if (await db.Users.AnyAsync(u => u.Login == login, ct))
            return Conflict("Логин уже занят");
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return Conflict("Email уже занят");

        var user = new User
        {
            Login = login,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FullName = req.FullName.Trim(),
            Phone = req.Phone,
            CreatedAt = DateTime.UtcNow,
            RoleId = req.RoleId
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = user.Id },
            new UserResponse(user.Id, user.Login, user.Email, user.FullName,
                user.Phone, user.CreatedAt, user.RoleId, null));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserResponse>> Update(int id, [FromBody] UserUpdateRequest req, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound();

        var email = req.Email.Trim().ToLower();
        if (await db.Users.AnyAsync(u => u.Id != id && u.Email == email, ct))
            return Conflict("Email уже занят");

        if (!await db.Roles.AnyAsync(r => r.Id == req.RoleId, ct))
            return BadRequest($"Роль с ID {req.RoleId} не найдена");

        user.Email = email;
        user.FullName = req.FullName.Trim();
        user.Phone = req.Phone;
        user.RoleId = req.RoleId;
        if (!string.IsNullOrWhiteSpace(req.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);

        await db.SaveChangesAsync(ct);

        return Ok(new UserResponse(user.Id, user.Login, user.Email, user.FullName,
            user.Phone, user.CreatedAt, user.RoleId, user.Role?.RoleName));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct);
        if (user is null) return NotFound();

        try
        {
            db.Users.Remove(user);
            await db.SaveChangesAsync(ct);
            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict("Нельзя удалить пользователя: есть связанные записи");
        }
    }
}