using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Data;

namespace OrgChartPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ActivitiesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ActivitiesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<ActivityDto>>> GetActivities([FromQuery] int limit = 20)
    {
        var list = await _db.Activities
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .Select(a => new ActivityDto(
                a.Id,
                a.Type.ToString(),
                a.Message,
                a.CreatedAt
            ))
            .ToListAsync();
        return Ok(list);
    }
}

public record ActivityDto(int Id, string Type, string Message, DateTime CreatedAt);
