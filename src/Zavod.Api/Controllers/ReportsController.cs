using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[Authorize(Roles = "Admin,Employee")]
public class ReportsController(ReportService reports) : ApiControllerBase
{
    [HttpGet("adoption-stats")]
    public async Task<ActionResult<AdoptionStatsResponse>> AdoptionStats(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
        => ToActionResult(await reports.AdoptionStatsAsync(from, to, ct));

    [HttpGet("animals-by-species-status")]
    public async Task<ActionResult<IEnumerable<AnimalSpeciesStatusItem>>> AnimalsBySpeciesStatus(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
        => ToActionResult(await reports.AnimalsBySpeciesStatusAsync(from, to, ct));

    [HttpGet("volunteer-activity")]
    public async Task<ActionResult<IEnumerable<VolunteerActivityItem>>> VolunteerActivity(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to,
        [FromQuery] int limit = 10, CancellationToken ct = default)
        => ToActionResult(await reports.VolunteerActivityAsync(from, to, limit, ct));

    [HttpGet("medical-summary")]
    public async Task<ActionResult<IEnumerable<MedicalSummaryItem>>> MedicalSummary(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
        => ToActionResult(await reports.MedicalSummaryAsync(from, to, ct));
}