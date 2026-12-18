using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record CareRecordResponse(
    int Id,
    DateOnly CareDate,
    string CareType,
    string? Notes,
    int AnimalId,
    int VolonterId);

public class CareRecordRequest
{
    public DateOnly CareDate { get; set; }

    [Required, StringLength(45, MinimumLength = 2)]
    public string CareType { get; set; } = string.Empty;

    public string? Notes { get; set; }

    [Range(1, int.MaxValue)]
    public int AnimalId { get; set; }

    [Range(1, int.MaxValue)]
    public int VolonterId { get; set; }
}