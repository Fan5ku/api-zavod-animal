using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Contracts;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class AnimalsController(AnimalService animals) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AnimalResponse>>> GetAll(
        [FromQuery] string? species, [FromQuery] string? status,
        [FromQuery] string? search, CancellationToken ct)
        => ToActionResult(await animals.GetAllAsync(species, status, search, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AnimalResponse>> GetById(int id, CancellationToken ct)
        => ToActionResult(await animals.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AnimalResponse>> Create(
        [FromBody] AnimalRequest req, CancellationToken ct)
        => ToActionResult(await animals.CreateAsync(req, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<AnimalResponse>> Update(
        int id, [FromBody] AnimalRequest req, CancellationToken ct)
        => ToActionResult(await animals.UpdateAsync(id, req, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => ToActionResult(await animals.DeleteAsync(id, ct));
}