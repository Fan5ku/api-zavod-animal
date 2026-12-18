using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Zavod.Api.Data.Entities;

namespace Zavod.Api.Services;

public class JwtTokenService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expiresMinutes;

    public JwtTokenService()
    {
        _secret = Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? throw new InvalidOperationException("JWT_SECRET не задан в .env");
        _issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "api-zavod-animal";
        _audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "zavod-client";
        _expiresMinutes = int.TryParse(
            Environment.GetEnvironmentVariable("JWT_EXPIRES_MINUTES"), out var m) ? m : 60;
    }

    public (string Token, int ExpiresInSeconds) Generate(User user)
    {
        var roleName = MapRoleToApi(user.Role?.RoleName, user.RoleId);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("userId", user.Id.ToString()),
            new("login", user.Login),
            new(ClaimTypes.Name, user.Login),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, roleName),
            new("role", roleName)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_expiresMinutes),
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), _expiresMinutes * 60);
    }

    public static string MapRoleToApi(string? dbRoleName, int roleId)
    {
        if (!string.IsNullOrWhiteSpace(dbRoleName))
        {
            switch (dbRoleName.Trim().ToLower())
            {
                case "админ": return "Admin";
                case "сотрудник": return "Employee";
                case "волонтер":
                case "волонтёр": return "Volunteer";
                case "посетитель": return "Visitor";
            }
        }

        return roleId switch
        {
            1 => "Admin",
            2 => "Employee",
            3 => "Volunteer",
            4 => "Visitor",
            _ => "Visitor"
        };
    }
}