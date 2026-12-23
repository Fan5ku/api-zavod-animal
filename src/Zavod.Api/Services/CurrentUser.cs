using System.Security.Claims;

namespace Zavod.Api.Services;

public record CurrentUser(int Id, string Login, string Role)
{
    public bool IsAdmin => Role == "Admin";
    public bool IsEmployee => Role == "Employee";
    public bool IsVolunteer => Role == "Volunteer";
    public bool IsVisitor => Role == "Visitor";
}

public static class ClaimsPrincipalExtensions
{
    public static CurrentUser? GetCurrentUser(this ClaimsPrincipal principal)
    {
        var idStr = principal.FindFirst("userId")?.Value;
        var login = principal.FindFirst("login")?.Value ?? string.Empty;
        var role = principal.FindFirst("role")?.Value ?? string.Empty;

        return int.TryParse(idStr, out var id)
            ? new CurrentUser(id, login, role)
            : null;
    }
}