namespace Zavod.Api.Contracts;

public record RoleResponse(int Id, string RoleName);

public record ActionHistoryResponse(
    int Id,
    string ActionType,
    string TableName,
    int AdminId,
    DateTime ActionTime);

public record AdoptionStatsResponse(
    DateOnly From,
    DateOnly To,
    int TotalApplications,
    int ApprovedCount,
    int RejectedCount,
    double ApprovalRatePercent,
    double AvgDecisionDays,
    IEnumerable<StatusCount> ByStatus);

public record StatusCount(string Status, int Count);

public record AnimalSpeciesStatusItem(string Species, string Status, int Count);

public record VolunteerActivityItem(
    int VolonterId,
    string? FullName,
    int CareRecordsCount,
    int EventsCount,
    DateOnly? LastActivityDate);

public record MedicalSummaryItem(
    string Month,
    int TotalExams,
    int HealthyCount,
    int UnhealthyCount);