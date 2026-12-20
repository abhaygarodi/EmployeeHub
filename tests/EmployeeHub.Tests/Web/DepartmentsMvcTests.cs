using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using EmployeeHub.Tests.Infrastructure;
using EmployeeHub.Web.Contracts;

namespace EmployeeHub.Tests.Web;

/// <summary>
/// End-to-end tests of the MVC Departments section: conventional routing, views,
/// model validation, anti-forgery protection and the Post/Redirect/Get flow.
/// </summary>
public sealed partial class DepartmentsMvcTests(EmployeeHubWebFactory factory) : IClassFixture<EmployeeHubWebFactory>
{
    // The factory's client keeps cookies, so the anti-forgery cookie and form token match.
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Index_lists_departments_and_renders_the_headcount_view_component()
    {
        var html = await _client.GetStringAsync("/Departments");

        Assert.Contains("Engineering", html);
        Assert.Contains("Active headcount", html); // from the view component
    }

    [Fact]
    public async Task Details_shows_the_people_in_the_department()
    {
        var engineering = await GetDepartmentAsync("Engineering");

        var html = await _client.GetStringAsync($"/Departments/Details/{engineering.Id}");

        Assert.Contains("Aarav Sharma", html);
    }

    [Fact]
    public async Task Details_for_unknown_department_returns_404()
    {
        var response = await _client.GetAsync("/Departments/Details/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_saves_the_department_and_redirects_to_its_details_page()
    {
        var response = await PostFormAsync("/Departments/Create", new() { ["Name"] = "Research", ["Description"] = "R&D" });

        // HttpClient followed the redirect (Post/Redirect/Get).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches(@"^/Departments/Details/\d+$", response.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Contains("Department &quot;Research&quot; was created.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_with_missing_name_redisplays_the_form_with_an_error()
    {
        var response = await PostFormAsync("/Departments/Create", new() { ["Name"] = "" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/Departments/Create", response.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Contains("The Name field is required.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Global_action_filter_logs_invalid_fields_for_mvc_and_api_controllers()
    {
        await PostFormAsync("/Departments/Create", new() { ["Name"] = "" });
        await _client.PostAsJsonAsync("/api/employees", new EmployeeInput { Email = "not-an-email" });

        Assert.Contains(factory.Logs.Messages, m => m.Contains("Model validation failed") && m.Contains("DepartmentsController.Create"));
        Assert.Contains(factory.Logs.Messages, m => m.Contains("Model validation failed") && m.Contains("EmployeesController.CreateEmployee"));
    }

    [Fact]
    public async Task Post_without_anti_forgery_token_is_rejected()
    {
        var response = await _client.PostAsync(
            "/Departments/Create",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["Name"] = "Sneaky" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Edit_renames_the_department()
    {
        var created = await CreateDepartmentViaApiAsync("Facilities");

        var response = await PostFormAsync($"/Departments/Edit/{created.Id}", new() { ["Name"] = "Workplace", ["Description"] = "Offices" });

        Assert.Contains("Department &quot;Workplace&quot; was updated.", await response.Content.ReadAsStringAsync());
        Assert.Equal("Workplace", (await GetDepartmentAsync("Workplace")).Name);
    }

    [Fact]
    public async Task Delete_of_a_department_with_employees_is_refused()
    {
        var engineering = await GetDepartmentAsync("Engineering");

        var response = await PostFormAsync($"/Departments/Delete/{engineering.Id}", new());

        Assert.Equal($"/Departments/Details/{engineering.Id}", response.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Contains("still has employees", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Delete_of_an_empty_department_removes_it()
    {
        var created = await CreateDepartmentViaApiAsync("Temporary");

        var response = await PostFormAsync($"/Departments/Delete/{created.Id}", new());

        Assert.Equal("/Departments", response.RequestMessage!.RequestUri!.AbsolutePath);
        var departments = await _client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");
        Assert.DoesNotContain(departments!, d => d.Id == created.Id);
    }

    /// <summary>
    /// Loads the form page first (GET and POST share a URL in this controller) to get a valid
    /// anti-forgery token, then posts the form like a browser would.
    /// </summary>
    private async Task<HttpResponseMessage> PostFormAsync(string url, Dictionary<string, string> fields)
    {
        var formPage = await _client.GetStringAsync(url);
        var token = AntiForgeryToken().Match(formPage);
        Assert.True(token.Success, $"No anti-forgery token found on {url}");
        fields["__RequestVerificationToken"] = token.Groups[1].Value;

        return await _client.PostAsync(url, new FormUrlEncodedContent(fields));
    }

    private async Task<DepartmentDto> GetDepartmentAsync(string name)
    {
        var departments = await _client.GetFromJsonAsync<List<DepartmentDto>>("/api/departments");
        return departments!.Single(d => d.Name == name);
    }

    private async Task<DepartmentDto> CreateDepartmentViaApiAsync(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/departments", new DepartmentInput { Name = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DepartmentDto>())!;
    }

    [GeneratedRegex(@"name=""__RequestVerificationToken"" type=""hidden"" value=""([^""]+)""")]
    private static partial Regex AntiForgeryToken();
}
