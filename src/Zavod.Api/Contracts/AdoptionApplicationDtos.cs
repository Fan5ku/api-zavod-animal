using System.ComponentModel.DataAnnotations;

namespace Zavod.Api.Contracts;

public record AdoptionApplicationResponse(
    int Id,
    string Status,
    DateOnly ApplicationDate,
    string? Comment,
    DateOnly? MeetingDate,
    string? ContractNumber,
    DateOnly? ContractDate,
    int AnimalId,
    int? EmployeeId,
    int VisitorId);

public class AdoptionApplicationCreateRequest
{
    [Range(1, int.MaxValue)]
    public int AnimalId { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }

    public DateOnly? ApplicationDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? VisitorId { get; set; }
}

public class AdoptionApplicationUpdateRequest
{
    [StringLength(500)]
    public string? Comment { get; set; }

    public DateOnly? MeetingDate { get; set; }
}

public class ScheduleMeetingRequest
{
    public DateOnly MeetingDate { get; set; }
}

public class ApproveApplicationRequest
{
    [Required, StringLength(45, MinimumLength = 2)]
    public string ContractNumber { get; set; } = string.Empty;

    public DateOnly ContractDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? EmployeeId { get; set; }
}

public class RejectApplicationRequest
{
    [StringLength(500)]
    public string? Reason { get; set; }
}