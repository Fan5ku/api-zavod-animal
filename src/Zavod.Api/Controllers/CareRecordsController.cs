using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/care-records")]
[Authorize(Roles = "Admin,Employee,Volunteer")]
public class CareRecordsController(CareRecordService records) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CareRecordResponse>>> GetAll(
        [FromQuery] int? animalId, [FromQuery] int? volonterId,
        [FromQuery] string? careType, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, CancellationToken ct)
        => ToActionResult(await records.GetAllAsync(animalId, volonterId, careType, from, to, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CareRecordResponse>> GetById(int id, CancellationToken ct)
        => ToActionResult(await records.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<CareRecordResponse>> Create(
        [FromBody] CareRecordRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await records.CreateAsync(req, current, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CareRecordResponse>> Update(
        int id, [FromBody] CareRecordRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await records.UpdateAsync(id, req, current, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => ToActionResult(await records.DeleteAsync(id, ct));
}