namespace Zavod.Api.Data.Entities;

public class MedicalRecord
{
    public int Id { get; set; }
    public DateOnly ExamDate { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string Treatment { get; set; } = string.Empty;
    public string? Vaccination { get; set; }
    public string HealthStatus { get; set; } = string.Empty;
    public int AnimalId { get; set; }
    public Animal? Animal { get; set; }
    public int EmployeeId { get; set; }
    public User? Employee { get; set; }
}