using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/medical-records")]
[Authorize(Roles = "Admin,Employee,Volunteer")]
public class MedicalRecordsController(MedicalRecordService records) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MedicalRecordResponse>>> GetAll(
        [FromQuery] int? animalId, [FromQuery] string? healthStatus,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        => ToActionResult(await records.GetAllAsync(animalId, healthStatus, from, to, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MedicalRecordResponse>> GetById(int id, CancellationToken ct)
        => ToActionResult(await records.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<MedicalRecordResponse>> Create(
        [FromBody] MedicalRecordRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await records.CreateAsync(req, current, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<MedicalRecordResponse>> Update(
        int id, [FromBody] MedicalRecordRequest req, CancellationToken ct)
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