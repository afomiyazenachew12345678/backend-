namespace OrgChartPro.API.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ColorCode { get; set; }

    public ICollection<Position> Positions { get; set; } = new List<Position>();
}
