using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Data;
using OrgChartPro.API.Models;

namespace OrgChartPro.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _db;

    public EmployeesController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Returns a flat list of employees shaped for the Angular frontend.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<EmployeeDto>>> GetEmployees()
    {
        var positions = await _db.Positions
            .Include(p => p.Department)
            .ToListAsync();

        var employees = positions.Select(MapToEmployeeDto).ToList();

        return Ok(employees);
    }

    /// <summary>
    /// Returns a hierarchical org chart compatible with the Angular HierarchyNode type.
    /// </summary>
    [HttpGet("org-chart")]
    public async Task<ActionResult<List<EmployeeNodeDto>>> GetEmployeeOrgChart()
    {
        var positions = await _db.Positions
            .Include(p => p.Department)
            .ToListAsync();

        var roots = positions.Where(p => p.ParentPositionId == null).ToList();

        var result = roots
            .Select(root => BuildEmployeeNode(root, positions))
            .ToList();

        return Ok(result);
    }

    private static EmployeeNodeDto BuildEmployeeNode(Position position, List<Position> allPositions)
    {
        var children = allPositions
            .Where(p => p.ParentPositionId == position.Id)
            .ToList();

        return new EmployeeNodeDto(
            Id: position.Id.ToString(),
            Name: position.EmployeeName ?? position.FullTitle ?? position.Title,
            Role: position.FullTitle ?? position.Title,
            Department: MapDepartmentName(position.Department.Name),
            ManagerId: position.ParentPositionId?.ToString(),
            Email: position.Email ?? string.Empty,
            Avatar: BuildAvatarUrl(position),
            Bio: position.Description,
            JoinDate: (position.CreatedAt == default ? DateTime.UtcNow : position.CreatedAt).ToString("yyyy-MM-dd"),
            Subordinates: children.Select(c => BuildEmployeeNode(c, allPositions)).ToList()
        );
    }

    private static string MapDepartmentName(string backendName) =>
        backendName switch
        {
            // Align backend department names with the Angular Department enum where possible
            "Technology" => "Engineering",
            "Executive" => "Operations",
            "Human Resources" => "Human Resources", // Matches HR enum value
            _ => backendName
        };

    private static string ReverseMapDepartmentName(string frontendName) =>
        frontendName switch
        {
            // Reverse mapping: from frontend enum to backend name
            "Engineering" => "Technology",
            "Operations" => "Executive",
            "Human Resources" => "Human Resources",
            _ => frontendName
        };

    /// <summary>
    /// Creates a new employee (position) from the Angular frontend.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> CreateEmployee([FromBody] CreateEmployeeRequest request)
    {
        // Map department name to department ID (try both frontend and backend names)
        var backendDeptName = ReverseMapDepartmentName(request.Department);
        var department = await _db.Departments
            .FirstOrDefaultAsync(d => d.Name == backendDeptName || d.Name == request.Department || MapDepartmentName(d.Name) == request.Department);
        
        if (department == null)
        {
            return BadRequest($"Department '{request.Department}' not found");
        }

        // Parse manager ID if provided
        int? parentPositionId = null;
        if (!string.IsNullOrWhiteSpace(request.ManagerId) && int.TryParse(request.ManagerId, out var managerIdInt))
        {
            parentPositionId = managerIdInt;
            // Verify manager exists
            var managerExists = await _db.Positions.AnyAsync(p => p.Id == managerIdInt);
            if (!managerExists)
            {
                return BadRequest($"Manager with ID '{request.ManagerId}' not found");
            }
        }

        var nextCode = await _db.Positions.CountAsync() + 1;
        var positionCode = $"POS-{nextCode:D3}";

        var position = new Position
        {
            PositionCode = positionCode,
            Title = request.Role,
            FullTitle = request.Role,
            Description = request.Bio,
            DepartmentId = department.Id,
            ParentPositionId = parentPositionId,
            EmployeeName = request.Name,
            Email = request.Email ?? string.Empty,
            CreatedAt = DateTime.TryParse(request.JoinDate, out var joinDate) ? joinDate : DateTime.UtcNow
        };

        _db.Positions.Add(position);
        await _db.SaveChangesAsync();

        await _db.Entry(position).Reference(p => p.Department).LoadAsync();

        return CreatedAtAction(nameof(GetEmployee), new { id = position.Id.ToString() }, MapToEmployeeDto(position));
    }

    /// <summary>
    /// Gets a single employee by ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<EmployeeDto>> GetEmployee(string id)
    {
        if (!int.TryParse(id, out var positionId))
        {
            return BadRequest("Invalid employee ID format");
        }

        var position = await _db.Positions
            .Include(p => p.Department)
            .FirstOrDefaultAsync(p => p.Id == positionId);

        if (position == null)
        {
            return NotFound();
        }

        return Ok(MapToEmployeeDto(position));
    }

    /// <summary>
    /// Updates an existing employee (position).
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<EmployeeDto>> UpdateEmployee(string id, [FromBody] UpdateEmployeeRequest request)
    {
        if (!int.TryParse(id, out var positionId))
        {
            return BadRequest("Invalid employee ID format");
        }

        var position = await _db.Positions
            .Include(p => p.Department)
            .FirstOrDefaultAsync(p => p.Id == positionId);

        if (position == null)
        {
            return NotFound();
        }

        // Update fields
        if (request.Name != null) position.EmployeeName = request.Name;
        if (request.Role != null)
        {
            position.Title = request.Role;
            position.FullTitle = request.Role;
        }
        if (request.Bio != null) position.Description = request.Bio;
        if (request.Email != null) position.Email = request.Email;
        
        // Update department if provided
        if (request.Department != null)
        {
            var backendDeptName = ReverseMapDepartmentName(request.Department);
            var department = await _db.Departments
                .FirstOrDefaultAsync(d => d.Name == backendDeptName || d.Name == request.Department || MapDepartmentName(d.Name) == request.Department);
            if (department != null)
            {
                position.DepartmentId = department.Id;
            }
        }

        // Update manager if provided
        if (request.ManagerId != null)
        {
            if (string.IsNullOrWhiteSpace(request.ManagerId))
            {
                position.ParentPositionId = null;
            }
            else if (int.TryParse(request.ManagerId, out var managerIdInt))
            {
                var managerExists = await _db.Positions.AnyAsync(p => p.Id == managerIdInt);
                if (managerExists)
                {
                    position.ParentPositionId = managerIdInt;
                }
            }
        }

        position.LastUpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _db.Entry(position).Reference(p => p.Department).LoadAsync();

        return Ok(MapToEmployeeDto(position));
    }

    /// <summary>
    /// Deletes an employee (position). Validates that no subordinates exist.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEmployee(string id)
    {
        if (!int.TryParse(id, out var positionId))
        {
            return BadRequest("Invalid employee ID format");
        }

        var position = await _db.Positions
            .Include(p => p.DirectReports)
            .FirstOrDefaultAsync(p => p.Id == positionId);

        if (position == null)
        {
            return NotFound();
        }

        // Check if employee has subordinates (matching frontend validation)
        if (position.DirectReports.Any())
        {
            return BadRequest($"Cannot delete employee '{position.EmployeeName ?? position.Title}' because they have active subordinates. Reassign the team first.");
        }

        _db.Positions.Remove(position);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static EmployeeDto MapToEmployeeDto(Position p)
    {
        return new EmployeeDto(
            Id: p.Id.ToString(),
            Name: p.EmployeeName ?? p.FullTitle ?? p.Title,
            Role: p.FullTitle ?? p.Title,
            Department: MapDepartmentName(p.Department.Name),
            ManagerId: p.ParentPositionId?.ToString(),
            Email: p.Email ?? string.Empty,
            Avatar: BuildAvatarUrl(p),
            Bio: p.Description,
            JoinDate: (p.CreatedAt == default ? DateTime.UtcNow : p.CreatedAt).ToString("yyyy-MM-dd")
        );
    }

    private static string BuildAvatarUrl(Position position)
    {
        // Deterministic placeholder avatar URL compatible with the existing frontend style
        var seed = string.IsNullOrWhiteSpace(position.EmployeeName)
            ? position.Title.Replace(' ', '-').ToLowerInvariant()
            : position.EmployeeName.Replace(' ', '-').ToLowerInvariant();

        return $"https://picsum.photos/seed/{seed}/200";
    }
}

public record EmployeeDto(
    string Id,
    string Name,
    string Role,
    string Department,
    string? ManagerId,
    string Email,
    string Avatar,
    string? Bio,
    string JoinDate
);

public record EmployeeNodeDto(
    string Id,
    string Name,
    string Role,
    string Department,
    string? ManagerId,
    string Email,
    string Avatar,
    string? Bio,
    string JoinDate,
    List<EmployeeNodeDto> Subordinates
);

public record CreateEmployeeRequest(
    string Name,
    string Role,
    string Department,
    string? ManagerId,
    string? Email,
    string? Bio,
    string? JoinDate
);

public record UpdateEmployeeRequest(
    string? Name,
    string? Role,
    string? Department,
    string? ManagerId,
    string? Email,
    string? Bio
);

