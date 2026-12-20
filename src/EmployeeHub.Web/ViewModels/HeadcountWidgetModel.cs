using EmployeeHub.Web.Contracts;

namespace EmployeeHub.Web.ViewModels;

public sealed record HeadcountWidgetModel(string Title, IReadOnlyList<DepartmentHeadcount> Departments)
{
    public int Largest => Departments.Count == 0 ? 0 : Departments.Max(d => d.ActiveEmployees);

    /// <summary>Bar width as a percentage of the largest department.</summary>
    public int WidthPercent(DepartmentHeadcount department) =>
        Largest == 0 ? 0 : department.ActiveEmployees * 100 / Largest;
}
