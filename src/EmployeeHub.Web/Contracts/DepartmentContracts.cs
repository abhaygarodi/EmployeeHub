using System.ComponentModel.DataAnnotations;

namespace EmployeeHub.Web.Contracts;

public sealed record DepartmentDto(int Id, string Name, string? Description, int EmployeeCount, decimal? AverageSalary);

public sealed class DepartmentInput
{
    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public static DepartmentInput From(DepartmentDto department) => new()
    {
        Name = department.Name,
        Description = department.Description,
    };
}

public sealed record DepartmentHeadcount(int DepartmentId, string DepartmentName, int ActiveEmployees);

public sealed record DashboardStats(
    int TotalEmployees,
    int ActiveEmployees,
    int DepartmentCount,
    decimal AverageSalary,
    int NewHiresLast90Days,
    IReadOnlyList<DepartmentHeadcount> Headcount,
    IReadOnlyList<EmployeeDto> RecentHires);
