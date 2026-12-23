namespace Zavod.Api.Data.Entities;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public int VolonterId { get; set; }
    public User? Volonter { get; set; }
}