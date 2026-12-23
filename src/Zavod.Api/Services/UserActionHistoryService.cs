using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;

namespace Zavod.Api.Services;

public class UserActionHistoryService(AppDbContext db)
{
    public async Task<ServiceResult<IEnumerable<ActionHistoryResponse>>> GetAllAsync(
        int? adminId, string? tableName, string? actionType,
        DateTime? from, DateTime? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<ActionHistoryResponse>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.UserActionHistories.AsNoTracking().AsQueryable();

        if (adminId.HasValue)
            query = query.Where(h => h.AdminId == adminId.Value);
        if (!string.IsNullOrWhiteSpace(tableName))
            query = query.Where(h => h.TableName == tableName.Trim());
        if (!string.IsNullOrWhiteSpace(actionType))
            query = query.Where(h => h.ActionType == actionType.Trim());
        if (from.HasValue)
            query = query.Where(h => h.ActionTime >= from.Value);
        if (to.HasValue)
            query = query.Where(h => h.ActionTime <= to.Value);

        var list = await query.OrderByDescending(h => h.ActionTime)
            .Select(h => new ActionHistoryResponse(
                h.Id, h.ActionType, h.TableName, h.AdminId, h.ActionTime))
            .ToListAsync(ct);

        return ServiceResult<IEnumerable<ActionHistoryResponse>>.Ok(list);
    }
}