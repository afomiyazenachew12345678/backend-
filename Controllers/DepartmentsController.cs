using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Data;
using OrgChartPro.API.Models;

namespace OrgChartPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DepartmentsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DepartmentDto>>> GetDepartments()
    {
        var list = await _db.Departments
            .Select(d => new DepartmentDto(
                d.Id,
                d.Name,
                d.ColorCode ?? "#3b82f6",
                d.Positions.Count
            ))
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DepartmentDto>> GetDepartment(int id)
    {
        var d = await _db.Departments
            .Include(x => x.Positions)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();
        return Ok(new DepartmentDto(
            d.Id,
            d.Name,
            d.ColorCode ?? "#3b82f6",
            d.Positions.Count
        ));
    }
}

public record DepartmentDto(int Id, string Name, string ColorCode, int PositionCount);
