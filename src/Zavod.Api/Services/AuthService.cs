using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts.Auth;
using Zavod.Api.Data;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class AuthService(AppDbContext db, JwtTokenService jwt)
{
    private static readonly PasswordHasher<User> Hasher = new();

    public async Task<ServiceResult<LoginResponse>> LoginAsync(
        LoginRequest req, CancellationToken ct)
    {
        var loginOrEmail = req.Login.Trim().ToLower();

        var user = await db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u =>
                u.Login.ToLower() == loginOrEmail ||
                u.Email.ToLower() == loginOrEmail, ct);

        if (user is null)
            return ServiceResult<LoginResponse>.Unauthorized("Неверный логин или пароль");

        var verify = Hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password);
        if (verify is PasswordVerificationResult.Failed)
            return ServiceResult<LoginResponse>.Unauthorized("Неверный логин или пароль");

        var (token, expiresAt) = jwt.Generate(user);
        var role = JwtTokenService.MapRoleToApi(user.Role?.RoleName, user.RoleId);

        return ServiceResult<LoginResponse>.Ok(new LoginResponse(
            token,
            expiresAt,
            new UserInfo(user.Id, user.Login, user.FullName, role)));
    }

    public async Task<ServiceResult<MeResponse>> MeAsync(
        CurrentUser current, CancellationToken ct)
    {
        var user = await db.Users
            .Include(u => u.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == current.Id, ct);

        if (user is null)
            return ServiceResult<MeResponse>.Unauthorized();

        var role = JwtTokenService.MapRoleToApi(user.Role?.RoleName, user.RoleId);

        return ServiceResult<MeResponse>.Ok(new MeResponse(
            user.Id,
            user.Login,
            user.Email,
            user.FullName,
            user.Phone,
            user.RoleId,
            role));
    }
}