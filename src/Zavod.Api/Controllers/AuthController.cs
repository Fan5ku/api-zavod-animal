using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts.Auth;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
public class AuthController(AuthService auth) : ApiControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest req, CancellationToken ct)
        => ToActionResult(await auth.LoginAsync(req, ct));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null)
            return Unauthorized();

        return ToActionResult(await auth.MeAsync(current, ct));
    }
}