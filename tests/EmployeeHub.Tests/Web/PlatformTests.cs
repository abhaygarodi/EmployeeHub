using System.Net;
using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Infrastructure;

namespace EmployeeHub.Tests.Web;

/// <summary>Pages, health checks, Swagger and middleware, tested through real HTTP requests.</summary>
public sealed class PlatformTests(EmployeeHubWebFactory factory) : IClassFixture<EmployeeHubWebFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/", "Dashboard")]
    [InlineData("/Employees", "Employees")]
    [InlineData("/Employees?search=sharma&sort=salary_desc", "Aarav Sharma")]
    [InlineData("/Employees/Create", "Add employee")]
    [InlineData("/Departments", "Add department")]
    public async Task Pages_render_successfully(string url, string expectedText)
    {
        var response = await _client.GetAsync(url);

        response.EnsureSuccessStatusCode();
        Assert.Contains(expectedText, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Details_page_for_unknown_employee_returns_404()
    {
        var response = await _client.GetAsync("/Employees/Details/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await _client.GetAsync("/health");

        response.EnsureSuccessStatusCode();
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Swagger_document_describes_the_api()
    {
        var json = await _client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/employees", json);
        Assert.Contains("/api/departments", json);
        Assert.Contains("Lists employees with optional search", json); // from XML doc comments
    }

    [Fact]
    public async Task Timing_middleware_adds_response_time_header()
    {
        var response = await _client.GetAsync("/api/departments");

        Assert.True(response.Headers.Contains(RequestTimingMiddleware.HeaderName));
    }
}
