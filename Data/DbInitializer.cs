using Microsoft.EntityFrameworkCore;
using OrgChartPro.API.Models;

namespace OrgChartPro.API.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Departments.AnyAsync()) return;

        // Seed departments
        db.Departments.AddRange(
            new Department { Id = 1, Name = "Executive", ColorCode = "#3b82f6" },
            new Department { Id = 2, Name = "Technology", ColorCode = "#3b82f6" },
            new Department { Id = 3, Name = "Finance", ColorCode = "#10b981" },
            new Department { Id = 4, Name = "Operations", ColorCode = "#8b5cf6" },
            new Department { Id = 5, Name = "Human Resources", ColorCode = "#f59e0b" }
        );
        await db.SaveChangesAsync();

        // Seed positions matching the UI mockup
        var exec = await db.Departments.FirstAsync(d => d.Name == "Executive");
        var tech = await db.Departments.FirstAsync(d => d.Name == "Technology");
        var finance = await db.Departments.FirstAsync(d => d.Name == "Finance");
        var ops = await db.Departments.FirstAsync(d => d.Name == "Operations");
        var hr = await db.Departments.FirstAsync(d => d.Name == "Human Resources");

        var ceo = new Position
        {
            PositionCode = "POS-001",
            Title = "CEO",
            FullTitle = "Chief Executive Officer",
            Description = "Leads the company and sets strategic direction.",
            DepartmentId = exec.Id,
            EmployeeName = "John Anderson",
            Email = "john.anderson@company.com",
            Phone = "+1 (555) 123-4567",
            IsManagement = true
        };
        db.Positions.Add(ceo);
        await db.SaveChangesAsync();

        var cto = new Position
        {
            PositionCode = "POS-002",
            Title = "CTO",
            FullTitle = "Chief Technology Officer",
            Description = "Leads technology strategy and oversees all technical operations.",
            DepartmentId = tech.Id,
            ParentPositionId = ceo.Id,
            EmployeeName = "Sarah Chen",
            Email = "sarah.chen@company.com",
            IsManagement = true
        };
        var cfo = new Position
        {
            PositionCode = "POS-003",
            Title = "CFO",
            FullTitle = "Chief Financial Officer",
            DepartmentId = finance.Id,
            ParentPositionId = ceo.Id,
            EmployeeName = "Michael Rodriguez",
            IsManagement = true
        };
        var coo = new Position
        {
            PositionCode = "POS-004",
            Title = "COO",
            FullTitle = "Chief Operating Officer",
            DepartmentId = ops.Id,
            ParentPositionId = ceo.Id,
            EmployeeName = "Emily Thompson",
            IsManagement = true
        };
        var hrDirector = new Position
        {
            PositionCode = "POS-007",
            Title = "HR Director",
            FullTitle = "Human Resources Director",
            DepartmentId = hr.Id,
            ParentPositionId = ceo.Id,
            EmployeeName = "David Wilson",
            IsManagement = true
        };
        db.Positions.AddRange(cto, cfo, coo, hrDirector);
        await db.SaveChangesAsync();

        var techLead = new Position
        {
            PositionCode = "POS-005",
            Title = "Tech Lead",
            DepartmentId = tech.Id,
            ParentPositionId = cto.Id,
            EmployeeName = "Kevin Martinez"
        };
        var pm = new Position
        {
            PositionCode = "POS-006",
            Title = "Project Manager",
            DepartmentId = tech.Id,
            ParentPositionId = cto.Id,
            EmployeeName = "Alex Morgan"
        };
        db.Positions.AddRange(techLead, pm);
        await db.SaveChangesAsync();

        db.Activities.AddRange(
            new Activity { Type = ActivityType.Add, Message = "Added \"Senior Developer\" under \"Tech Lead\"", CreatedAt = DateTime.UtcNow.AddHours(-2) },
            new Activity { Type = ActivityType.Edit, Message = "Updated description for \"Project Manager\" position", CreatedAt = DateTime.UtcNow.AddDays(-1) },
            new Activity { Type = ActivityType.Move, Message = "Moved \"QA Engineer\" to report to \"Tech Lead\"", CreatedAt = DateTime.UtcNow.AddDays(-2) },
            new Activity { Type = ActivityType.Add, Message = "Created new department: \"Customer Support\"", CreatedAt = DateTime.UtcNow.AddDays(-3) }
        );
        await db.SaveChangesAsync();
    }
}
