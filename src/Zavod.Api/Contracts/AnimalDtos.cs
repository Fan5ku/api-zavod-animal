using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record AnimalResponse(
    int Id,
    string Name,
    string Species,
    DateOnly? BirthDay,
    string? SpecialMark,
    DateOnly AdmissionDate,
    string Status);

public class AnimalRequest
{
    [Required, StringLength(45, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(45, MinimumLength = 2)]
    public string Species { get; set; } = string.Empty;

    public DateOnly? BirthDay { get; set; }

    [StringLength(45)]
    public string? SpecialMark { get; set; }

    public DateOnly AdmissionDate { get; set; }

    [Required]
    public string Status { get; set; } = "готов к усыновлению";
}