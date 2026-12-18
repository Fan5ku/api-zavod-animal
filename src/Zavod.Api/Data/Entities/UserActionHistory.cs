namespace Zavod.Api.Data.Entities;

public class UserActionHistory
{
    public int Id { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public int AdminId { get; set; }
    public User? Admin { get; set; }
    public DateTime ActionTime { get; set; }
}