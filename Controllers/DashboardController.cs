using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Data;

namespace OrgChartPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db) => _db = db;

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        var totalPositions = await _db.Positions.CountAsync();
        var departmentCount = await _db.Departments.CountAsync();

        var positions = await _db.Positions
            .Select(p => new { p.Id, p.ParentPositionId })
            .ToListAsync();
        var maxDepth = 0;
        foreach (var p in positions.Where(x => x.ParentPositionId == null))
        {
            var d = GetDepth(p.Id, positions.Select(x => (x.Id, x.ParentPositionId)).ToList());
            if (d > maxDepth) maxDepth = d;
        }

        var teamCount = await _db.Departments.CountAsync(d => d.Positions.Any());

        return Ok(new DashboardStatsDto(
            totalPositions,
            departmentCount,
            maxDepth,
            teamCount
        ));
    }

    private static int GetDepth(int id, List<(int Id, int? ParentPositionId)> positions)
    {
        var children = positions.Where(x => x.ParentPositionId == id).ToList();
        if (children.Count == 0) return 1;
        return 1 + children.Max(c => GetDepth(c.Id, positions));
    }
}

public record DashboardStatsDto(
    int TotalPositions,
    int Departments,
    int MaxDepth,
    int Teams
);
