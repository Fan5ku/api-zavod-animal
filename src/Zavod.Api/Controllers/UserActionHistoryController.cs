using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;

namespace Zavod.Api.Controllers;

[ApiController]
[Route("api/user-action-history")]
[Authorize(Roles = "Admin")]
public class UserActionHistoryController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ActionHistoryResponse>>> GetAll(
        [FromQuery] int? adminId, [FromQuery] string? tableName,
        [FromQuery] string? actionType, [FromQuery] DateTime? from,
        [FromQuery] DateTime? to, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Дата 'from' не может быть больше 'to'");

        var query = db.UserActionHistories.AsNoTracking().AsQueryable();
        if (adminId.HasValue) query = query.Where(h => h.AdminId == adminId.Value);
        if (!string.IsNullOrWhiteSpace(tableName))
            query = query.Where(h => h.TableName == tableName.Trim());
        if (!string.IsNullOrWhiteSpace(actionType))
            query = query.Where(h => h.ActionType == actionType.Trim());
        if (from.HasValue) query = query.Where(h => h.ActionTime >= from.Value);
        if (to.HasValue) query = query.Where(h => h.ActionTime <= to.Value);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(h => h.ActionTime)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(h => new ActionHistoryResponse(
                h.Id, h.ActionType, h.TableName, h.AdminId, h.ActionTime))
            .ToListAsync(ct);

        return Ok(new PagedResult<ActionHistoryResponse>(items, total, page, pageSize));
    }
}