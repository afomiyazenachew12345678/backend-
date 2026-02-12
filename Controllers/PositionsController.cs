using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Data;
using OrgChartPro.API.Models;
using OrgChartPro.API.Models.DTOs;

namespace OrgChartPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PositionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PositionsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<PagedResult<PositionListItemDto>>> GetPositions(
        [FromQuery] string? search,
        [FromQuery] int? departmentId,
        [FromQuery] int? reportsToId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = _db.Positions
            .Include(p => p.Department)
            .Include(p => p.ParentPosition)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(p =>
                p.Title.ToLower().Contains(term) ||
                (p.EmployeeName != null && p.EmployeeName.ToLower().Contains(term)) ||
                (p.Description != null && p.Description.ToLower().Contains(term)));
        }

        if (departmentId.HasValue)
            query = query.Where(p => p.DepartmentId == departmentId);

        if (reportsToId.HasValue)
            query = query.Where(p => p.ParentPositionId == reportsToId);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PositionListItemDto(
                p.Id,
                p.PositionCode,
                p.Title,
                p.Department.Name,
                p.ParentPosition != null ? p.ParentPosition.Title : null,
                p.DirectReports.Count
            ))
            .ToListAsync();

        return Ok(new PagedResult<PositionListItemDto>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PositionDto>> GetPosition(int id)
    {
        var p = await _db.Positions
            .Include(x => x.Department)
            .Include(x => x.ParentPosition)
            .Include(x => x.DirectReports)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null) return NotFound();

        return Ok(new PositionDto(
            p.Id,
            p.PositionCode,
            p.Title,
            p.FullTitle,
            p.Description,
            p.EmployeeName,
            p.Email,
            p.Phone,
            p.Department.Name,
            p.ParentPositionId,
            p.ParentPosition?.Title,
            p.DirectReports.Count,
            p.CreatedAt,
            p.LastUpdatedAt
        ));
    }

    [HttpPost]
    public async Task<ActionResult<PositionDto>> CreatePosition([FromBody] CreatePositionRequest req)
    {
        var nextCode = await _db.Positions.CountAsync() + 1;
        var positionCode = $"POS-{nextCode:D3}";

        var position = new Position
        {
            PositionCode = positionCode,
            Title = req.Title,
            FullTitle = req.FullTitle ?? req.Title,
            Description = req.Description,
            DepartmentId = req.DepartmentId,
            ParentPositionId = req.ParentPositionId,
            IsManagement = req.IsManagement,
            RequiresApprovalForDirectReports = req.RequiresApprovalForDirectReports,
            EmployeeName = req.EmployeeName,
            Email = req.Email,
            Phone = req.Phone
        };

        _db.Positions.Add(position);
        _db.Activities.Add(new Activity
        {
            Type = ActivityType.Add,
            Message = $"Added \"{position.Title}\" under \"{position.ParentPosition?.Title ?? "root"}\"",
            PositionId = position.Id
        });
        await _db.SaveChangesAsync();

        await _db.Entry(position)
            .Reference(p => p.Department)
            .LoadAsync();
        await _db.Entry(position)
            .Reference(p => p.ParentPosition)
            .LoadAsync();

        return CreatedAtAction(nameof(GetPosition), new { id = position.Id }, new PositionDto(
            position.Id,
            position.PositionCode,
            position.Title,
            position.FullTitle,
            position.Description,
            position.EmployeeName,
            position.Email,
            position.Phone,
            position.Department.Name,
            position.ParentPositionId,
            position.ParentPosition?.Title,
            0,
            position.CreatedAt,
            position.LastUpdatedAt
        ));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PositionDto>> UpdatePosition(int id, [FromBody] UpdatePositionRequest req)
    {
        var p = await _db.Positions
            .Include(x => x.Department)
            .Include(x => x.ParentPosition)
            .Include(x => x.DirectReports)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null) return NotFound();

        if (req.Title != null) p.Title = req.Title;
        if (req.FullTitle != null) p.FullTitle = req.FullTitle;
        if (req.Description != null) p.Description = req.Description;
        if (req.DepartmentId.HasValue) p.DepartmentId = req.DepartmentId.Value;
        if (req.ParentPositionId.HasValue) p.ParentPositionId = req.ParentPositionId;
        if (req.IsManagement.HasValue) p.IsManagement = req.IsManagement.Value;
        if (req.RequiresApprovalForDirectReports.HasValue)
            p.RequiresApprovalForDirectReports = req.RequiresApprovalForDirectReports.Value;
        if (req.EmployeeName != null) p.EmployeeName = req.EmployeeName;
        if (req.Email != null) p.Email = req.Email;
        if (req.Phone != null) p.Phone = req.Phone;

        p.LastUpdatedAt = DateTime.UtcNow;

        _db.Activities.Add(new Activity
        {
            Type = ActivityType.Edit,
            Message = $"Updated description for \"{p.Title}\" position",
            PositionId = p.Id
        });
        await _db.SaveChangesAsync();

        return Ok(new PositionDto(
            p.Id,
            p.PositionCode,
            p.Title,
            p.FullTitle,
            p.Description,
            p.EmployeeName,
            p.Email,
            p.Phone,
            p.Department.Name,
            p.ParentPositionId,
            p.ParentPosition?.Title,
            p.DirectReports.Count,
            p.CreatedAt,
            p.LastUpdatedAt
        ));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePosition(
        int id,
        [FromQuery] bool reassignToParent = true)
    {
        var p = await _db.Positions
            .Include(x => x.DirectReports)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null) return NotFound();

        if (reassignToParent && p.ParentPositionId != null)
        {
            foreach (var child in p.DirectReports)
                child.ParentPositionId = p.ParentPositionId;
        }
        else
        {
            await DeletePositionTree(p.Id);
        }

        _db.Positions.Remove(p);
        _db.Activities.Add(new Activity
        {
            Type = ActivityType.Delete,
            Message = $"Deleted position \"{p.Title}\"",
            PositionId = null
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task DeletePositionTree(int positionId)
    {
        var children = await _db.Positions
            .Where(x => x.ParentPositionId == positionId)
            .ToListAsync();
        foreach (var child in children)
            await DeletePositionTree(child.Id);
        _db.Positions.RemoveRange(
            await _db.Positions.Where(x => x.ParentPositionId == positionId).ToListAsync());
    }

    [HttpGet("org-chart")]
    public async Task<ActionResult<List<OrgChartNodeDto>>> GetOrgChart()
    {
        var all = await _db.Positions
            .Include(p => p.Department)
            .Include(p => p.DirectReports)
            .ToListAsync();

        var roots = all.Where(p => p.ParentPositionId == null).ToList();
        var result = roots.Select(p => BuildNode(p, all)).ToList();
        return Ok(result);
    }

    private static OrgChartNodeDto BuildNode(Position p, List<Position> all)
    {
        var children = all.Where(x => x.ParentPositionId == p.Id).ToList();
        return new OrgChartNodeDto(
            p.Id,
            p.PositionCode,
            p.Title,
            p.EmployeeName,
            p.Department.Name,
            p.ParentPosition?.Title,
            children.Select(c => BuildNode(c, all)).ToList()
        );
    }
}

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);
