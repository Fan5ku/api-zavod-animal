using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record UserResponse(
    int Id,
    string Login,
    string Email,
    string FullName,
    string? Phone,
    DateTime CreatedAt,
    int RoleId,
    string? RoleName);

public class UserCreateRequest
{
    [Required, StringLength(45, MinimumLength = 2)]
    public string Login { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(45)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;

    [Required, StringLength(45, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(45)]
    public string? Phone { get; set; }

    [Range(1, 4)]
    public int RoleId { get; set; }
}

public class UserUpdateRequest
{
    [Required, EmailAddress, StringLength(45)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(45, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(45)]
    public string? Phone { get; set; }

    [Range(1, 4)]
    public int RoleId { get; set; }

    [StringLength(100, MinimumLength = 6)]
    public string? Password { get; set; }
}