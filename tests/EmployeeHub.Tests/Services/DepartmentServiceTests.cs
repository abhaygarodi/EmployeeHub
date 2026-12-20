using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeHub.Tests.Services;

public sealed class DepartmentServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    private DepartmentService CreateService() =>
        new(_database.CreateContext(), NullLogger<DepartmentService>.Instance);

    [Fact]
    public async Task GetAllAsync_returns_headcount_and_average_salary_per_department()
    {
        var engineering = await _database.AddDepartmentAsync("Engineering");
        await _database.AddDepartmentAsync("Legal");
        await _database.AddEmployeeAsync(engineering, "A", "One", salary: 1_000_000);
        await _database.AddEmployeeAsync(engineering, "B", "Two", salary: 2_000_000);

        var departments = await CreateService().GetAllAsync();

        Assert.Equal(["Engineering", "Legal"], departments.Select(d => d.Name));
        Assert.Equal(2, departments[0].EmployeeCount);
        Assert.Equal(1_500_000m, departments[0].AverageSalary);
        Assert.Null(departments[1].AverageSalary);
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_name_ignoring_case()
    {
        await _database.AddDepartmentAsync("Engineering");

        var result = await CreateService().CreateAsync(new DepartmentInput { Name = "  engineering " });

        Assert.Equal(ServiceErrorKind.Conflict, result.ErrorKind);
    }

    [Fact]
    public async Task DeleteAsync_blocks_a_department_that_still_has_employees()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        await _database.AddEmployeeAsync(departmentId, "Jane", "Doe");

        var result = await CreateService().DeleteAsync(departmentId);

        Assert.Equal(ServiceErrorKind.Conflict, result.ErrorKind);
        await using var db = _database.CreateContext();
        Assert.True(await db.Departments.AnyAsync(d => d.Id == departmentId));
    }

    [Fact]
    public async Task DeleteAsync_removes_an_empty_department()
    {
        var departmentId = await _database.AddDepartmentAsync("Legal");

        var result = await CreateService().DeleteAsync(departmentId);

        Assert.True(result.Succeeded);
        await using var db = _database.CreateContext();
        Assert.False(await db.Departments.AnyAsync());
    }

    [Fact]
    public async Task GetByIdAsync_returns_department_or_null()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        await _database.AddEmployeeAsync(departmentId, "Jane", "Doe", salary: 1_200_000);

        var found = await CreateService().GetByIdAsync(departmentId);
        var missing = await CreateService().GetByIdAsync(999);

        Assert.Equal("Engineering", found!.Name);
        Assert.Equal(1, found.EmployeeCount);
        Assert.Equal(1_200_000m, found.AverageSalary);
        Assert.Null(missing);
    }

    [Fact]
    public async Task GetHeadcountAsync_counts_only_active_employees()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        await _database.AddEmployeeAsync(departmentId, "Active", "One");
        await _database.AddEmployeeAsync(departmentId, "Former", "Two", isActive: false);

        var headcount = Assert.Single(await CreateService().GetHeadcountAsync());

        Assert.Equal(1, headcount.ActiveEmployees);
    }

    [Fact]
    public async Task UpdateAsync_renames_department_and_allows_changing_only_the_case()
    {
        var departmentId = await _database.AddDepartmentAsync("engineering");

        var result = await CreateService().UpdateAsync(departmentId, new DepartmentInput { Name = "Engineering", Description = " Builds things " });

        Assert.True(result.Succeeded);
        Assert.Equal("Engineering", result.Value!.Name);
        Assert.Equal("Builds things", result.Value.Description);
    }

    [Fact]
    public async Task UpdateAsync_rejects_a_name_used_by_another_department()
    {
        await _database.AddDepartmentAsync("Engineering");
        var salesId = await _database.AddDepartmentAsync("Sales");

        var result = await CreateService().UpdateAsync(salesId, new DepartmentInput { Name = "ENGINEERING" });

        Assert.Equal(ServiceErrorKind.Conflict, result.ErrorKind);
        Assert.True(result.Errors.ContainsKey(nameof(DepartmentInput.Name)));
    }

    [Fact]
    public async Task UpdateAsync_returns_not_found_for_missing_department()
    {
        var result = await CreateService().UpdateAsync(999, new DepartmentInput { Name = "Legal" });

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task DeleteAsync_returns_not_found_for_missing_department()
    {
        var result = await CreateService().DeleteAsync(42);

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    public void Dispose() => _database.Dispose();
}
