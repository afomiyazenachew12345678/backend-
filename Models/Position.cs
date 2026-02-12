namespace OrgChartPro.API.Models;

public class Position
{
    public int Id { get; set; }
    public string PositionCode { get; set; } = string.Empty; // e.g. POS-001
    public string Title { get; set; } = string.Empty;
    public string? FullTitle { get; set; } // e.g. Chief Executive Officer
    public string? Description { get; set; }
    public string? EmployeeName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsManagement { get; set; }
    public bool RequiresApprovalForDirectReports { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUpdatedAt { get; set; }
    public DateTime? LastReviewedAt { get; set; }

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public int? ParentPositionId { get; set; }
    public Position? ParentPosition { get; set; }
    public ICollection<Position> DirectReports { get; set; } = new List<Position>();

    // Statistics (can be computed or stored)
    public int? TeamSize { get; set; }
    public int? MaxDepth { get; set; }
    public decimal? AverageSalary { get; set; }
    public decimal? Budget { get; set; }
}
