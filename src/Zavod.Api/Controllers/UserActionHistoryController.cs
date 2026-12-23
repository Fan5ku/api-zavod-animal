using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/user-action-history")]
[Authorize(Roles = "Admin")]
public class UserActionHistoryController(UserActionHistoryService history) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ActionHistoryResponse>>> GetAll(
        [FromQuery] int? adminId, [FromQuery] string? tableName,
        [FromQuery] string? actionType, [FromQuery] DateTime? from,
        [FromQuery] DateTime? to, CancellationToken ct)
        => ToActionResult(await history.GetAllAsync(adminId, tableName, actionType, from, to, ct));
}