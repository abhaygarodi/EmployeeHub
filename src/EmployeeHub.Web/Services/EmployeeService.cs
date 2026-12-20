using System.Linq.Expressions;
using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Data;
using EmployeeHub.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Web.Services;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetPagedAsync(EmployeeQuery query, CancellationToken cancellationToken = default);

    Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<EmployeeDto>> CreateAsync(EmployeeInput input, CancellationToken cancellationToken = default);

    Task<ServiceResult<EmployeeDto>> UpdateAsync(int id, EmployeeInput input, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class EmployeeService(AppDbContext db, ILogger<EmployeeService> logger) : IEmployeeService
{
    /// <summary>
    /// Projection used by every read: EF Core translates it to a single SQL SELECT
    /// with a JOIN, so only the columns the DTO needs are fetched.
    /// </summary>
    internal static readonly Expression<Func<Employee, EmployeeDto>> ToDto = e => new EmployeeDto(
        e.Id,
        e.FirstName,
        e.LastName,
        e.FirstName + " " + e.LastName,
        e.Email,
        e.JobTitle,
        e.Salary,
        e.HireDate,
        e.IsActive,
        e.DepartmentId,
        e.Department!.Name);

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(EmployeeQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, EmployeeQuery.MaxPageSize);

        IQueryable<Employee> employees = db.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            employees = employees.Where(e =>
                EF.Functions.Like(e.FirstName, pattern) ||
                EF.Functions.Like(e.LastName, pattern) ||
                EF.Functions.Like(e.Email, pattern) ||
                EF.Functions.Like(e.JobTitle, pattern));
        }

        if (query.DepartmentId is int departmentId)
        {
            employees = employees.Where(e => e.DepartmentId == departmentId);
        }

        var totalCount = await employees.CountAsync(cancellationToken);

        var items = await ApplySort(employees, query.Sort)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<EmployeeDto>(items, page, pageSize, totalCount);
    }

    public Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Employees.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ServiceResult<EmployeeDto>> CreateAsync(EmployeeInput input, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(input.Email);

        if (!await db.Departments.AnyAsync(d => d.Id == input.DepartmentId, cancellationToken))
        {
            return ServiceResult<EmployeeDto>.Invalid(nameof(EmployeeInput.DepartmentId), "The selected department does not exist.");
        }

        if (await db.Employees.AnyAsync(e => e.Email == email, cancellationToken))
        {
            return ServiceResult<EmployeeDto>.Conflict(nameof(EmployeeInput.Email), "An employee with this email already exists.");
        }

        var employee = new Employee();
        Apply(input, employee, email);
        db.Employees.Add(employee);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created employee {EmployeeId} in department {DepartmentId}", employee.Id, employee.DepartmentId);

        return ServiceResult<EmployeeDto>.Success((await GetByIdAsync(employee.Id, cancellationToken))!);
    }

    public async Task<ServiceResult<EmployeeDto>> UpdateAsync(int id, EmployeeInput input, CancellationToken cancellationToken = default)
    {
        var employee = await db.Employees.FindAsync([id], cancellationToken);
        if (employee is null)
        {
            return ServiceResult<EmployeeDto>.NotFound();
        }

        var email = NormalizeEmail(input.Email);

        if (!await db.Departments.AnyAsync(d => d.Id == input.DepartmentId, cancellationToken))
        {
            return ServiceResult<EmployeeDto>.Invalid(nameof(EmployeeInput.DepartmentId), "The selected department does not exist.");
        }

        if (await db.Employees.AnyAsync(e => e.Email == email && e.Id != id, cancellationToken))
        {
            return ServiceResult<EmployeeDto>.Conflict(nameof(EmployeeInput.Email), "An employee with this email already exists.");
        }

        Apply(input, employee, email);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated employee {EmployeeId}", id);

        return ServiceResult<EmployeeDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        // ExecuteDeleteAsync issues a single DELETE statement without loading the entity first.
        var deleted = await db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);

        if (deleted > 0)
        {
            logger.LogInformation("Deleted employee {EmployeeId}", id);
        }

        return deleted > 0;
    }

    private static IQueryable<Employee> ApplySort(IQueryable<Employee> employees, string? sort)
    {
        var descending = sort?.EndsWith(EmployeeSort.DescendingSuffix, StringComparison.OrdinalIgnoreCase) ?? false;
        var key = descending ? sort![..^EmployeeSort.DescendingSuffix.Length] : sort;

        return key?.ToLowerInvariant() switch
        {
            "department" => descending
                ? employees.OrderByDescending(e => e.Department!.Name).ThenBy(e => e.LastName)
                : employees.OrderBy(e => e.Department!.Name).ThenBy(e => e.LastName),
            // SQLite cannot ORDER BY a decimal column, so sort on a double cast. Doubles are exact
            // enough to order salaries, and the cast also translates on SQL Server.
            "salary" => descending
                ? employees.OrderByDescending(e => (double)e.Salary).ThenBy(e => e.Id)
                : employees.OrderBy(e => (double)e.Salary).ThenBy(e => e.Id),
            "hiredate" => descending
                ? employees.OrderByDescending(e => e.HireDate).ThenBy(e => e.Id)
                : employees.OrderBy(e => e.HireDate).ThenBy(e => e.Id),
            _ => descending
                ? employees.OrderByDescending(e => e.LastName).ThenByDescending(e => e.FirstName)
                : employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName),
        };
    }

    private static void Apply(EmployeeInput input, Employee employee, string normalizedEmail)
    {
        employee.FirstName = input.FirstName.Trim();
        employee.LastName = input.LastName.Trim();
        employee.Email = normalizedEmail;
        employee.JobTitle = input.JobTitle.Trim();
        employee.Salary = input.Salary;
        employee.HireDate = input.HireDate;
        employee.IsActive = input.IsActive;
        employee.DepartmentId = input.DepartmentId;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
