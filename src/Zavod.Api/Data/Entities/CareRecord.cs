namespace Zavod.Api.Data.Entities;

public class CareRecord
{
    public int Id { get; set; }
    public DateTime CareDate { get; set; }
    public string CareType { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int AnimalId { get; set; }
    public Animal? Animal { get; set; }
    public int VolonterId { get; set; }
    public User? Volonter { get; set; }
}