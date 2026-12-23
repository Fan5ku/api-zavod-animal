namespace Zavod.Api.Data.Entities;

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public int RoleId { get; set; }
    public Role? Role { get; set; }

    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public ICollection<CareRecord> CareRecords { get; set; } = new List<CareRecord>();
    public ICollection<AdoptionApplication> EmployeeApplications { get; set; } = new List<AdoptionApplication>();
    public ICollection<AdoptionApplication> VisitorApplications { get; set; } = new List<AdoptionApplication>();
    public ICollection<Event> Events { get; set; } = new List<Event>();
    public ICollection<UserActionHistory> ActionHistories { get; set; } = new List<UserActionHistory>();
}