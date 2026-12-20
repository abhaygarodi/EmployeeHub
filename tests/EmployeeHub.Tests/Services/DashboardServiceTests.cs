using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeHub.Tests.Services;

public sealed class DashboardServiceTests : IDisposable
{
    private static readonly DateTimeOffset Today = new(2026, 6, 30, 12, 0, 0, TimeSpan.Zero);
    private readonly SqliteTestDatabase _database = new();

    [Fact]
    public async Task GetStatsAsync_calculates_totals_averages_and_new_hires_relative_to_today()
    {
        var engineering = await _database.AddDepartmentAsync("Engineering");
        var sales = await _database.AddDepartmentAsync("Sales");
        await _database.AddEmployeeAsync(engineering, "New", "Hire", salary: 1_000_000, hireDate: new DateOnly(2026, 6, 1));
        await _database.AddEmployeeAsync(engineering, "Long", "Timer", salary: 3_000_000, hireDate: new DateOnly(2020, 1, 1));
        await _database.AddEmployeeAsync(sales, "Former", "Staff", salary: 9_000_000, hireDate: new DateOnly(2019, 1, 1), isActive: false);

        var service = CreateService();
        var stats = await service.GetStatsAsync();

        Assert.Equal(3, stats.TotalEmployees);
        Assert.Equal(2, stats.ActiveEmployees);
        Assert.Equal(2, stats.DepartmentCount);
        Assert.Equal(2_000_000m, stats.AverageSalary); // inactive staff are excluded
        Assert.Equal(1, stats.NewHiresLast90Days);
        Assert.Equal("New Hire", stats.RecentHires[0].FullName);
        Assert.Equal(0, stats.Headcount.Single(h => h.DepartmentName == "Sales").ActiveEmployees);
    }

    [Fact]
    public async Task GetStatsAsync_handles_an_empty_database()
    {
        var service = CreateService();

        var stats = await service.GetStatsAsync();

        Assert.Equal(0, stats.TotalEmployees);
        Assert.Equal(0m, stats.AverageSalary);
        Assert.Empty(stats.RecentHires);
    }

    private DashboardService CreateService() => new(
        _database.CreateContext(),
        new DepartmentService(_database.CreateContext(), NullLogger<DepartmentService>.Instance),
        new FixedTimeProvider(Today));

    public void Dispose() => _database.Dispose();

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
