using Microsoft.EntityFrameworkCore;
using Zavod.Api.Contracts;
using Zavod.Api.Data;

namespace Zavod.Api.Services;

public class VolunteerActivityRow
{
    public int VolonterId { get; set; }
    public string? FullName { get; set; }
    public int CareRecordsCount { get; set; }
    public int EventsCount { get; set; }
    public DateTime? LastActivityDate { get; set; }
}

public class ReportService(AppDbContext db)
{
    public async Task<ServiceResult<AdoptionStatsResponse>> AdoptionStatsAsync(
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (from > to)
            return ServiceResult<AdoptionStatsResponse>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var toDt = to.ToDateTime(TimeOnly.MinValue);

        var byStatus = await db.AdoptionApplications.AsNoTracking()
            .Where(a => a.ApplicationDate >= fromDt && a.ApplicationDate <= toDt)
            .GroupBy(a => a.Status)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .ToListAsync(ct);

        var total = byStatus.Sum(x => x.Count);
        var approved = byStatus.FirstOrDefault(x => x.Status == "одобрено")?.Count ?? 0;
        var rejected = byStatus.FirstOrDefault(x => x.Status == "отказано")?.Count ?? 0;

        var avgDays = await db.Database
            .SqlQueryRaw<double>(
                "SELECT CAST(COALESCE(AVG(DATEDIFF(contract_date, application_date)), 0) AS DOUBLE) AS Value " +
                "FROM adoption_application " +
                "WHERE application_date >= {0} AND application_date <= {1} AND contract_date IS NOT NULL",
                fromDt, toDt)
            .SingleAsync(ct);

        return ServiceResult<AdoptionStatsResponse>.Ok(new AdoptionStatsResponse(
            from, to, total, approved, rejected,
            total == 0 ? 0 : Math.Round(approved * 100.0 / total, 2),
            Math.Round(avgDays, 2),
            byStatus));
    }

    public async Task<ServiceResult<IEnumerable<AnimalSpeciesStatusItem>>> AnimalsBySpeciesStatusAsync(
        DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (from.HasValue && to.HasValue && from > to)
            return ServiceResult<IEnumerable<AnimalSpeciesStatusItem>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var query = db.Animals.AsNoTracking().AsQueryable();
        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AdmissionDate >= fromDt);
        }
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AdmissionDate <= toDt);
        }

        var result = await query
            .GroupBy(a => new { a.Species, a.Status })
            .Select(g => new AnimalSpeciesStatusItem(g.Key.Species, g.Key.Status, g.Count()))
            .ToListAsync(ct);

        return ServiceResult<IEnumerable<AnimalSpeciesStatusItem>>.Ok(result);
    }

    public async Task<ServiceResult<IEnumerable<VolunteerActivityItem>>> VolunteerActivityAsync(
        DateOnly from, DateOnly to, int limit, CancellationToken ct)
    {
        if (from > to)
            return ServiceResult<IEnumerable<VolunteerActivityItem>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        limit = Math.Clamp(limit, 1, 50);
        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var toDt = to.ToDateTime(TimeOnly.MinValue);

        var rows = await db.Database.SqlQueryRaw<VolunteerActivityRow>(
            """
            SELECT
                u.id AS VolonterId,
                u.full_name AS FullName,
                COALESCE(c.cnt, 0) AS CareRecordsCount,
                COALESCE(e.cnt, 0) AS EventsCount,
                CASE
                    WHEN c.last_date IS NULL AND e.last_date IS NULL THEN NULL
                    WHEN c.last_date IS NULL THEN e.last_date
                    WHEN e.last_date IS NULL THEN c.last_date
                    WHEN c.last_date >= e.last_date THEN c.last_date
                    ELSE e.last_date
                END AS LastActivityDate
            FROM `user` u
            LEFT JOIN (
                SELECT volonter_id, COUNT(*) AS cnt, MAX(care_date) AS last_date
                FROM care_record
                WHERE care_date >= {0} AND care_date <= {1}
                GROUP BY volonter_id
            ) c ON c.volonter_id = u.id
            LEFT JOIN (
                SELECT volonter_id, COUNT(*) AS cnt, MAX(`date`) AS last_date
                FROM `event`
                WHERE `date` >= {0} AND `date` <= {1}
                GROUP BY volonter_id
            ) e ON e.volonter_id = u.id
            WHERE c.cnt IS NOT NULL OR e.cnt IS NOT NULL
            ORDER BY (COALESCE(c.cnt, 0) + COALESCE(e.cnt, 0)) DESC
            LIMIT {2}
            """,
            fromDt, toDt, limit).ToListAsync(ct);

        var result = rows.Select(r => new VolunteerActivityItem(
            r.VolonterId,
            r.FullName,
            r.CareRecordsCount,
            r.EventsCount,
            r.LastActivityDate.HasValue
                ? DateOnly.FromDateTime(r.LastActivityDate.Value)
                : null)).ToList();

        return ServiceResult<IEnumerable<VolunteerActivityItem>>.Ok(result);
    }

    public async Task<ServiceResult<IEnumerable<MedicalSummaryItem>>> MedicalSummaryAsync(
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (from > to)
            return ServiceResult<IEnumerable<MedicalSummaryItem>>.BadRequest(
                "Дата 'from' не может быть больше 'to'");

        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var toDt = to.ToDateTime(TimeOnly.MinValue);

        var rows = await db.MedicalRecords.AsNoTracking()
            .Where(m => m.ExamDate >= fromDt && m.ExamDate <= toDt)
            .GroupBy(m => new { m.ExamDate.Year, m.ExamDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                TotalExams = g.Count(),
                HealthyCount = g.Sum(x => x.HealthStatus == "здоров" ? 1 : 0),
                UnhealthyCount = g.Sum(x => x.HealthStatus != "здоров" ? 1 : 0)
            })
            .ToListAsync(ct);

        var result = rows.Select(r => new MedicalSummaryItem(
            $"{r.Year:D4}-{r.Month:D2}",
            r.TotalExams,
            r.HealthyCount,
            r.UnhealthyCount)).ToList();

        return ServiceResult<IEnumerable<MedicalSummaryItem>>.Ok(result);
    }
}