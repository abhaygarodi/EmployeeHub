using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Web.Services;

public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default);
}

/// <remarks>
/// Uses <see cref="TimeProvider"/> rather than DateTime.UtcNow so tests can control "today".
/// Queries run one after another on purpose: a DbContext is not thread-safe.
/// </remarks>
public sealed class DashboardService(AppDbContext db, IDepartmentService departments, TimeProvider timeProvider) : IDashboardService
{
    public async Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var newHireCutoff = today.AddDays(-90);
        var employees = db.Employees.AsNoTracking();

        var total = await employees.CountAsync(cancellationToken);
        var active = await employees.CountAsync(e => e.IsActive, cancellationToken);
        var departmentCount = await db.Departments.CountAsync(cancellationToken);
        var averageSalary = await employees.Where(e => e.IsActive).AverageAsync(e => (decimal?)e.Salary, cancellationToken) ?? 0m;
        var newHires = await employees.CountAsync(e => e.HireDate >= newHireCutoff, cancellationToken);
        var headcount = await departments.GetHeadcountAsync(cancellationToken);

        var recentHires = await employees
            .OrderByDescending(e => e.HireDate)
            .Take(5)
            .Select(EmployeeService.ToDto)
            .ToListAsync(cancellationToken);

        return new DashboardStats(total, active, departmentCount, averageSalary, newHires, headcount, recentHires);
    }
}
