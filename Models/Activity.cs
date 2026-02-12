namespace OrgChartPro.API.Models;

public enum ActivityType
{
    Add,
    Edit,
    Move,
    Delete
}

public class Activity
{
    public int Id { get; set; }
    public ActivityType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? PositionId { get; set; }
    public Position? Position { get; set; }
}
