using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts.Auth;

public class LoginRequest
{
    [Required(ErrorMessage = "Login обязателен")]
    [StringLength(45, MinimumLength = 2)]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password обязателен")]
    [StringLength(100, MinimumLength = 4)]
    public string Password { get; set; } = string.Empty;
}

public record LoginResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    string Role,
    int UserId,
    string Login,
    string FullName);

public record MeResponse(
    int Id,
    string Login,
    string Email,
    string FullName,
    string? Phone,
    int RoleId,
    string Role);