using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class EventsController(EventService events) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponse>>> GetAll(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] int? volonterId, CancellationToken ct)
        => ToActionResult(await events.GetAllAsync(from, to, volonterId, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventResponse>> GetById(int id, CancellationToken ct)
        => ToActionResult(await events.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Employee,Volunteer")]
    public async Task<ActionResult<EventResponse>> Create(
        [FromBody] EventRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await events.CreateAsync(req, current, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee,Volunteer")]
    public async Task<ActionResult<EventResponse>> Update(
        int id, [FromBody] EventRequest req, CancellationToken ct)
    {
        var current = User.GetCurrentUser();
        if (current is null) return Unauthorized();
        return ToActionResult(await events.UpdateAsync(id, req, current, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => ToActionResult(await events.DeleteAsync(id, ct));
}