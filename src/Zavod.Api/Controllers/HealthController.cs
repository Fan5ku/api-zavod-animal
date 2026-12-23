using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Data;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[AllowAnonymous]
public class HealthController(AppDbContext db) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Check(CancellationToken ct) =>
        await db.Database.CanConnectAsync(ct)
            ? Ok(new { status = "ok", database = "zavod" })
            : StatusCode(503, new { status = "db_unavailable" });
}