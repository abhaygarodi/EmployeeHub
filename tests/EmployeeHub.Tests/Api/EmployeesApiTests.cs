using System.Net;
using System.Net.Http.Json;
using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeHub.Tests.Api;

public sealed class EmployeesApiTests(EmployeeHubWebFactory factory) : IClassFixture<EmployeeHubWebFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_returns_a_page_of_seeded_employees()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<EmployeeDto>>("/api/employees?pageSize=5&sort=name");

        Assert.NotNull(page);
        Assert.Equal(5, page.Items.Count);
        Assert.True(page.TotalCount >= 18);
        Assert.Equal(page.Items.OrderBy(e => e.LastName).Select(e => e.Id), page.Items.Select(e => e.Id));
    }

    [Fact]
    public async Task Get_filters_by_search_text()
    {
        var page = await _client.GetFromJsonAsync<PagedResult<EmployeeDto>>("/api/employees?search=fernandes");

        var employee = Assert.Single(page!.Items);
        Assert.Equal("Maya Fernandes", employee.FullName);
    }

    [Fact]
    public async Task Get_by_unknown_id_returns_404_problem_details()
    {
        var response = await _client.GetAsync("/api/employees/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Post_creates_employee_and_returns_location_header()
    {
        var input = await NewInputAsync("created.via.api@employeehub.dev");

        var response = await _client.PostAsJsonAsync("/api/employees", input);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<EmployeeDto>();
        Assert.Equal($"/api/employees/{created!.Id}", response.Headers.Location?.AbsolutePath);

        var fetched = await _client.GetFromJsonAsync<EmployeeDto>(response.Headers.Location);
        Assert.Equal("created.via.api@employeehub.dev", fetched!.Email);
    }

    [Fact]
    public async Task Post_with_invalid_input_returns_400_validation_problem()
    {
        var input = new EmployeeInput
        {
            FirstName = "",
            Email = "not-an-email",
            Salary = 5,
            HireDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10),
        };

        var response = await _client.PostAsJsonAsync("/api/employees", input);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(nameof(EmployeeInput.FirstName), problem!.Errors.Keys);
        Assert.Contains(nameof(EmployeeInput.Email), problem.Errors.Keys);
        Assert.Contains(nameof(EmployeeInput.Salary), problem.Errors.Keys);
        Assert.Contains(nameof(EmployeeInput.HireDate), problem.Errors.Keys);
        Assert.Contains(nameof(EmployeeInput.DepartmentId), problem.Errors.Keys);
    }

    [Fact]
    public async Task Post_with_an_existing_email_returns_409_conflict()
    {
        var input = await NewInputAsync("MAYA.FERNANDES@employeehub.dev");

        var response = await _client.PostAsJsonAsync("/api/employees", input);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Put_updates_employee()
    {
        var created = await CreateEmployeeAsync("to.update@employeehub.dev");
        var input = await NewInputAsync("to.update@employeehub.dev");
        input.JobTitle = "Engineering Manager";
        input.Salary = 2_750_000;

        var response = await _client.PutAsJsonAsync($"/api/employees/{created.Id}", input);

        response.EnsureSuccessStatusCode();
        var updated = await response.Content.ReadFromJsonAsync<EmployeeDto>();
        Assert.Equal("Engineering Manager", updated!.JobTitle);
        Assert.Equal(2_750_000m, updated.Salary);
    }

    [Fact]
    public async Task Delete_returns_204_then_the_employee_is_gone()
    {
        var created = await CreateEmployeeAsync("to.delete@employeehub.dev");

        var deleteResponse = await _client.DeleteAsync($"/api/employees/{created.Id}");
        var getResponse = await _client.GetAsync($"/api/employees/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    private async Task<EmployeeInput> NewInputAsync(string email)
    {
        var departments = await _client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");
        return new EmployeeInput
        {
            FirstName = "Test",
            LastName = "User",
            Email = email,
            JobTitle = ".NET Developer",
            Salary = 1_300_000,
            HireDate = new DateOnly(2025, 3, 3),
            DepartmentId = departments!.First(d => d.Name == "Engineering").Id,
        };
    }

    private async Task<EmployeeDto> CreateEmployeeAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/employees", await NewInputAsync(email));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EmployeeDto>())!;
    }
}
