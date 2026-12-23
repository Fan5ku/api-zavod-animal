using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;

namespace Zavod.Api.Services;

public class RoleService(AppDbContext db)
{
    public async Task<ServiceResult<IEnumerable<RoleResponse>>> GetAllAsync(CancellationToken ct)
    {
        var roles = await db.Roles.AsNoTracking()
            .OrderBy(r => r.Id)
            .Select(r => new RoleResponse(r.Id, r.RoleName))
            .ToListAsync(ct);

        return ServiceResult<IEnumerable<RoleResponse>>.Ok(roles);
    }
}