using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[Authorize(Roles = "Admin,Employee")]
public class RolesController(RoleService roles) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoleResponse>>> GetAll(CancellationToken ct)
        => ToActionResult(await roles.GetAllAsync(ct));
}