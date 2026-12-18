using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record EventResponse(
    int Id,
    string Name,
    DateOnly Date,
    string? Description,
    string? Notes,
    int VolonterId);

public class EventRequest
{
    [Required, StringLength(45, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public string? Description { get; set; }
    public string? Notes { get; set; }

    [Range(1, int.MaxValue)]
    public int VolonterId { get; set; }
}