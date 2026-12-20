using System.Net;
using System.Net.Http.Json;
using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Contracts;

namespace EmployeeHub.Tests.Api;

public sealed class DepartmentsApiTests(EmployeeHubWebFactory factory) : IClassFixture<EmployeeHubWebFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_returns_seeded_departments_with_headcount()
    {
        var departments = await _client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");

        Assert.Contains(departments!, d => d.Name == "Engineering" && d.EmployeeCount >= 6);
        Assert.Equal(departments!.OrderBy(d => d.Name).Select(d => d.Name), departments!.Select(d => d.Name));
    }

    [Fact]
    public async Task Post_creates_department_and_rejects_duplicates()
    {
        var first = await _client.PostAsJsonAsync("/api/departments", new DepartmentInput { Name = "Legal" });
        var duplicate = await _client.PostAsJsonAsync("/api/departments", new DepartmentInput { Name = "legal" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Post_with_missing_name_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/departments", new DepartmentInput { Name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_is_refused_while_the_department_has_employees()
    {
        var departments = await _client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");
        var engineering = departments!.First(d => d.Name == "Engineering");

        var response = await _client.DeleteAsync($"/api/departments/{engineering.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_returns_company_figures()
    {
        var stats = await _client.GetFromJsonAsync<DashboardStats>("/api/dashboard");

        Assert.True(stats!.TotalEmployees >= 18);
        Assert.True(stats.ActiveEmployees < stats.TotalEmployees);
        Assert.True(stats.AverageSalary > 0);
        Assert.Equal(5, stats.RecentHires.Count);
    }
}
