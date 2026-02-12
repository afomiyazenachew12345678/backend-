namespace OrgChartPro.API.Models.DTOs;

public record PositionDto(
    int Id,
    string PositionCode,
    string Title,
    string? FullTitle,
    string? Description,
    string? EmployeeName,
    string? Email,
    string? Phone,
    string DepartmentName,
    int? ParentPositionId,
    string? ReportsToName,
    int DirectReportsCount,
    DateTime CreatedAt,
    DateTime? LastUpdatedAt
);

public record CreatePositionRequest(
    string Title,
    string? FullTitle,
    string? Description,
    int DepartmentId,
    int? ParentPositionId,
    bool IsManagement = false,
    bool RequiresApprovalForDirectReports = false,
    string? EmployeeName = null,
    string? Email = null,
    string? Phone = null
);

public record UpdatePositionRequest(
    string? Title,
    string? FullTitle,
    string? Description,
    int? DepartmentId,
    int? ParentPositionId,
    bool? IsManagement,
    bool? RequiresApprovalForDirectReports,
    string? EmployeeName,
    string? Email,
    string? Phone
);

public record PositionListItemDto(
    int Id,
    string PositionCode,
    string Title,
    string DepartmentName,
    string? ReportsToName,
    int DirectReportsCount
);

public record OrgChartNodeDto(
    int Id,
    string PositionCode,
    string Title,
    string? EmployeeName,
    string DepartmentName,
    string? ReportsToInfo,
    List<OrgChartNodeDto> Children
);
