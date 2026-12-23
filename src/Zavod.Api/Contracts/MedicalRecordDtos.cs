using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record MedicalRecordResponse(
    int Id,
    DateOnly ExamDate,
    string Diagnosis,
    string Treatment,
    string? Vaccination,
    string HealthStatus,
    int AnimalId,
    int EmployeeId);

public class MedicalRecordRequest
{
    public DateOnly ExamDate { get; set; }

    [Required, StringLength(45)]
    public string Diagnosis { get; set; } = string.Empty;

    [Required]
    public string Treatment { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Vaccination { get; set; }

    [Required]
    public string HealthStatus { get; set; } = "здоров";

    [Range(1, int.MaxValue)]
    public int AnimalId { get; set; }

    [Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }
}