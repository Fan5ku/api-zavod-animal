using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/adoption-applications")]
[Authorize]
public class AdoptionApplicationsController(AdoptionService service) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AdoptionApplicationResponse>>> GetAll(
        [FromQuery] string? status, [FromQuery] int? animalId,
        [FromQuery] int? visitorId, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await service.GetAllAsync(status, animalId, visitorId, from, to, current, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdoptionApplicationResponse>> GetById(int id, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await service.GetByIdAsync(id, current, ct));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Employee,Visitor")]
    public async Task<ActionResult<AdoptionApplicationResponse>> Create(
        [FromBody] AdoptionApplicationCreateRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await service.CreateAsync(req, current, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AdoptionApplicationResponse>> Update(
        int id, [FromBody] AdoptionApplicationUpdateRequest req, CancellationToken ct)
        => ToActionResult(await service.UpdateAsync(id, req, ct));

    [HttpPost("{id:int}/schedule-meeting")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AdoptionApplicationResponse>> ScheduleMeeting(
        int id, [FromBody] ScheduleMeetingRequest req, CancellationToken ct)
        => ToActionResult(await service.ScheduleMeetingAsync(id, req, ct));

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<IActionResult> Approve(
        int id, [FromBody] ApproveApplicationRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await service.ApproveAsync(id, req, current, ct));
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AdoptionApplicationResponse>> Reject(
        int id, [FromBody] RejectApplicationRequest req, CancellationToken ct)
        => ToActionResult(await service.RejectAsync(id, req, ct));
}