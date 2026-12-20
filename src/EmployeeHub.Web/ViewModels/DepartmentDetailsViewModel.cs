using EmployeeHub.Web.Contracts;

namespace EmployeeHub.Web.ViewModels;

/// <summary>Everything the Departments/Details view needs, in one strongly typed object.</summary>
public sealed record DepartmentDetailsViewModel(
    DepartmentDto Department,
    IReadOnlyList<EmployeeDto> Employees,
    int TotalEmployees)
{
    public bool HasMoreEmployees => TotalEmployees > Employees.Count;

    public bool CanDelete => Department.EmployeeCount == 0;
}
