namespace Zavod.Api.Data.Entities;

public class AdoptionApplication
{
    public int Id { get; set; }
    public string Status { get; set; } = "на рассмотрении";
    public DateOnly ApplicationDate { get; set; }
    public string? Comment { get; set; }
    public DateOnly? MeetingDate { get; set; }
    public string? ContractNumber { get; set; }
    public DateOnly? ContractDate { get; set; }
    public int AnimalId { get; set; }
    public Animal? Animal { get; set; }
    public int? EmployeeId { get; set; }
    public User? Employee { get; set; }
    public int VisitorId { get; set; }
    public User? Visitor { get; set; }
}