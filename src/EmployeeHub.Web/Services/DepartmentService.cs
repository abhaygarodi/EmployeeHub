using System.Linq.Expressions;
using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Data;
using EmployeeHub.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Web.Services;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<DepartmentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Active employees per department, used by the headcount chart.</summary>
    Task<IReadOnlyList<DepartmentHeadcount>> GetHeadcountAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<DepartmentDto>> CreateAsync(DepartmentInput input, CancellationToken cancellationToken = default);

    Task<ServiceResult<DepartmentDto>> UpdateAsync(int id, DepartmentInput input, CancellationToken cancellationToken = default);

    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class DepartmentService(AppDbContext db, ILogger<DepartmentService> logger) : IDepartmentService
{
    private static readonly Expression<Func<Department, DepartmentDto>> ToDto = d => new DepartmentDto(
        d.Id,
        d.Name,
        d.Description,
        d.Employees.Count,
        d.Employees.Average(e => (decimal?)e.Salary));

    public async Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

    public Task<DepartmentDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Departments.AsNoTracking()
            .Where(d => d.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DepartmentHeadcount>> GetHeadcountAsync(CancellationToken cancellationToken = default) =>
        await db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentHeadcount(d.Id, d.Name, d.Employees.Count(e => e.IsActive)))
            .ToListAsync(cancellationToken);

    public async Task<ServiceResult<DepartmentDto>> CreateAsync(DepartmentInput input, CancellationToken cancellationToken = default)
    {
        var name = input.Name.Trim();

        if (await NameTakenAsync(name, excludingId: null, cancellationToken))
        {
            return ServiceResult<DepartmentDto>.Conflict(nameof(DepartmentInput.Name), "A department with this name already exists.");
        }

        var department = new Department { Name = name, Description = Clean(input.Description) };
        db.Departments.Add(department);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created department {DepartmentId}", department.Id);

        return ServiceResult<DepartmentDto>.Success(new DepartmentDto(department.Id, department.Name, department.Description, 0, null));
    }

    public async Task<ServiceResult<DepartmentDto>> UpdateAsync(int id, DepartmentInput input, CancellationToken cancellationToken = default)
    {
        var department = await db.Departments.FindAsync([id], cancellationToken);
        if (department is null)
        {
            return ServiceResult<DepartmentDto>.NotFound();
        }

        var name = input.Name.Trim();
        if (await NameTakenAsync(name, excludingId: id, cancellationToken))
        {
            return ServiceResult<DepartmentDto>.Conflict(nameof(DepartmentInput.Name), "A department with this name already exists.");
        }

        department.Name = name;
        department.Description = Clean(input.Description);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated department {DepartmentId}", id);

        return ServiceResult<DepartmentDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await db.Departments
            .Where(d => d.Id == id)
            .Select(d => new { d.Id, d.Name, HasEmployees = d.Employees.Any() })
            .FirstOrDefaultAsync(cancellationToken);

        if (department is null)
        {
            return ServiceResult<bool>.NotFound();
        }

        if (department.HasEmployees)
        {
            return ServiceResult<bool>.Conflict("Id", $"\"{department.Name}\" still has employees. Move or remove them first.");
        }

        await db.Departments.Where(d => d.Id == id).ExecuteDeleteAsync(cancellationToken);
        logger.LogInformation("Deleted department {DepartmentId}", id);

        return ServiceResult<bool>.Success(true);
    }

    private Task<bool> NameTakenAsync(string name, int? excludingId, CancellationToken cancellationToken)
    {
        var lowered = name.ToLower();
        return db.Departments.AnyAsync(d => d.Name.ToLower() == lowered && d.Id != excludingId, cancellationToken);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
