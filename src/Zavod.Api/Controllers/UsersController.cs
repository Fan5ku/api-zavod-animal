using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class UsersController(UserService users) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll(
        [FromQuery] int? roleId, [FromQuery] string? search, CancellationToken ct)
        => ToActionResult(await users.GetAllAsync(roleId, search, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserResponse>> GetById(int id, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await users.GetByIdAsync(id, current, ct));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserResponse>> Create(
        [FromBody] UserCreateRequest req, CancellationToken ct)
        => ToActionResult(await users.CreateAsync(req, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserResponse>> Update(
        int id, [FromBody] UserUpdateRequest req, CancellationToken ct)
        => ToActionResult(await users.UpdateAsync(id, req, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => ToActionResult(await users.DeleteAsync(id, ct));
}