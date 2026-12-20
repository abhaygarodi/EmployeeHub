using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeHub.Tests.Services;

public sealed class EmployeeServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    private EmployeeService CreateService() =>
        new(_database.CreateContext(), NullLogger<EmployeeService>.Instance);

    [Fact]
    public async Task CreateAsync_saves_employee_with_trimmed_lowercase_email_and_audit_timestamp()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        var input = SqliteTestDatabase.NewInput(departmentId, email: "  Jane.Doe@Example.COM ");

        var result = await CreateService().CreateAsync(input);

        Assert.True(result.Succeeded);
        Assert.Equal("jane.doe@example.com", result.Value!.Email);
        Assert.Equal("Engineering", result.Value.DepartmentName);

        await using var db = _database.CreateContext();
        var saved = await db.Employees.SingleAsync();
        Assert.NotEqual(default, saved.CreatedAtUtc);
        Assert.Null(saved.UpdatedAtUtc);
    }

    [Fact]
    public async Task CreateAsync_rejects_duplicate_email_regardless_of_case()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        await _database.AddEmployeeAsync(departmentId, "Jane", "Doe"); // jane.doe@test.dev

        var result = await CreateService().CreateAsync(SqliteTestDatabase.NewInput(departmentId, email: "JANE.DOE@test.dev"));

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorKind.Conflict, result.ErrorKind);
        Assert.True(result.Errors.ContainsKey(nameof(EmployeeInput.Email)));
    }

    [Fact]
    public async Task CreateAsync_rejects_unknown_department()
    {
        var result = await CreateService().CreateAsync(SqliteTestDatabase.NewInput(departmentId: 999));

        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
        Assert.True(result.Errors.ContainsKey(nameof(EmployeeInput.DepartmentId)));
    }

    [Fact]
    public async Task GetPagedAsync_filters_by_search_text_and_department()
    {
        var engineering = await _database.AddDepartmentAsync("Engineering");
        var sales = await _database.AddDepartmentAsync("Sales");
        await _database.AddEmployeeAsync(engineering, "Maya", "Fernandes");
        await _database.AddEmployeeAsync(engineering, "Daniel", "Okafor");
        await _database.AddEmployeeAsync(sales, "Mayank", "Shah");

        var bySearch = await CreateService().GetPagedAsync(new EmployeeQuery { Search = "may" });
        var bySearchAndDepartment = await CreateService().GetPagedAsync(new EmployeeQuery { Search = "may", DepartmentId = sales });

        Assert.Equal(2, bySearch.TotalCount);
        var only = Assert.Single(bySearchAndDepartment.Items);
        Assert.Equal("Mayank Shah", only.FullName);
    }

    [Fact]
    public async Task GetPagedAsync_sorts_by_salary_descending_and_pages_results()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        await _database.AddEmployeeAsync(departmentId, "Low", "Paid", salary: 500_000);
        await _database.AddEmployeeAsync(departmentId, "Mid", "Paid", salary: 1_500_000);
        await _database.AddEmployeeAsync(departmentId, "High", "Paid", salary: 3_000_000);

        var firstPage = await CreateService().GetPagedAsync(new EmployeeQuery { Sort = "salary_desc", Page = 1, PageSize = 2 });
        var secondPage = await CreateService().GetPagedAsync(new EmployeeQuery { Sort = "salary_desc", Page = 2, PageSize = 2 });

        Assert.Equal(["High", "Mid"], firstPage.Items.Select(e => e.FirstName));
        Assert.Equal(["Low"], secondPage.Items.Select(e => e.FirstName));
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.True(firstPage.HasNext);
        Assert.False(secondPage.HasNext);
    }

    [Fact]
    public async Task GetPagedAsync_clamps_out_of_range_paging_values()
    {
        var result = await CreateService().GetPagedAsync(new EmployeeQuery { Page = -3, PageSize = 5_000 });

        Assert.Equal(1, result.Page);
        Assert.Equal(EmployeeQuery.MaxPageSize, result.PageSize);
    }

    [Fact]
    public async Task UpdateAsync_returns_not_found_for_missing_employee()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");

        var result = await CreateService().UpdateAsync(12345, SqliteTestDatabase.NewInput(departmentId));

        Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
    }

    [Fact]
    public async Task UpdateAsync_allows_keeping_own_email_and_sets_updated_timestamp()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        var id = await _database.AddEmployeeAsync(departmentId, "Jane", "Doe");
        var input = SqliteTestDatabase.NewInput(departmentId, email: "jane.doe@test.dev");
        input.JobTitle = "Senior .NET Developer";

        var result = await CreateService().UpdateAsync(id, input);

        Assert.True(result.Succeeded);
        Assert.Equal("Senior .NET Developer", result.Value!.JobTitle);

        await using var db = _database.CreateContext();
        Assert.NotNull((await db.Employees.SingleAsync(e => e.Id == id)).UpdatedAtUtc);
    }

    [Fact]
    public async Task DeleteAsync_removes_employee_and_reports_missing_ones()
    {
        var departmentId = await _database.AddDepartmentAsync("Engineering");
        var id = await _database.AddEmployeeAsync(departmentId, "Jane", "Doe");

        Assert.True(await CreateService().DeleteAsync(id));
        Assert.False(await CreateService().DeleteAsync(id));

        await using var db = _database.CreateContext();
        Assert.False(await db.Employees.AnyAsync());
    }

    public void Dispose() => _database.Dispose();
}
