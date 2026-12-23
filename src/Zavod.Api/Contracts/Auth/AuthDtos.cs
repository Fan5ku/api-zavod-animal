using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts.Auth;

public class LoginRequest
{
    [Required, StringLength(45, MinimumLength = 2)]
    public string Login { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 4)]
    public string Password { get; set; } = string.Empty;
}

public record UserInfo(int Id, string Login, string FullName, string Role);

public record LoginResponse(string Token, DateTime ExpiresAt, UserInfo User);

public record MeResponse(
    int Id,
    string Login,
    string Email,
    string FullName,
    string? Phone,
    int RoleId,
    string Role);