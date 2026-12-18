using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts.Auth;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, JwtTokenService jwt) : ControllerBase
{
    private static readonly PasswordHasher<User> Hasher = new();

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest req, CancellationToken ct)
    {
        var loginOrEmail = req.Login.Trim().ToLower();

        var user = await db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u =>
                u.Login.ToLower() == loginOrEmail ||
                u.Email.ToLower() == loginOrEmail, ct);

        if (user is null)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        if (!VerifyPassword(user, req.Password))
            return Unauthorized(new { message = "Неверный логин или пароль" });

        var (token, expiresIn) = jwt.Generate(user);
        var apiRole = JwtTokenService.MapRoleToApi(user.Role?.RoleName, user.RoleId);

        return Ok(new LoginResponse(
            token,
            "Bearer",
            expiresIn,
            apiRole,
            user.Id,
            user.Login,
            user.FullName));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken ct)
    {
        var idClaim = User.FindFirst("userId")?.Value
                   ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(idClaim, out var userId))
            return Unauthorized();

        var user = await db.Users.Include(u => u.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
            return Unauthorized();

        return Ok(new MeResponse(
            user.Id,
            user.Login,
            user.Email,
            user.FullName,
            user.Phone,
            user.RoleId,
            JwtTokenService.MapRoleToApi(user.Role?.RoleName, user.RoleId)));
    }

    private static bool VerifyPassword(User user, string plainPassword)
    {
        var stored = user.PasswordHash ?? string.Empty;

        if (stored.StartsWith("AQAAAA", StringComparison.Ordinal))
        {
            var result = Hasher.VerifyHashedPassword(user, stored, plainPassword);
            return result is PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded;
        }

        return string.Equals(stored, plainPassword, StringComparison.Ordinal);
    }
}