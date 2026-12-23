namespace Zavod.Api.Data.Entities;

public class Animal
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public DateTime? BirthDay { get; set; }
    public string? SpecialMark { get; set; }
    public DateTime AdmissionDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public ICollection<CareRecord> CareRecords { get; set; } = new List<CareRecord>();
    public ICollection<AdoptionApplication> AdoptionApplications { get; set; } = new List<AdoptionApplication>();
}