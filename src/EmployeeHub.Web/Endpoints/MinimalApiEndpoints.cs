using System.ComponentModel.DataAnnotations;
using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EmployeeHub.Web.Endpoints;

/// <summary>
/// Departments and dashboard endpoints written with Minimal APIs (route groups + TypedResults),
/// next to the controller-based <see cref="Controllers.EmployeesController"/>, to show both styles.
/// </summary>
public static class MinimalApiEndpoints
{
    public static RouteGroupBuilder MapMinimalApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        var departments = api.MapGroup("/departments").WithTags("Departments");

        departments.MapGet("/", GetDepartments)
            .WithName("GetDepartments")
            .WithSummary("Lists departments with headcount and average salary.");

        departments.MapPost("/", CreateDepartment)
            .WithName("CreateDepartment")
            .WithSummary("Creates a department.");

        departments.MapDelete("/{id:int}", DeleteDepartment)
            .WithName("DeleteDepartment")
            .WithSummary("Deletes a department. Fails with 409 while it still has employees.");

        api.MapGet("/dashboard", GetDashboard)
            .WithTags("Dashboard")
            .WithName("GetDashboard")
            .WithSummary("Company-wide figures shown on the dashboard page.");

        return api;
    }

    private static async Task<Ok<IReadOnlyList<DepartmentDto>>> GetDepartments(IDepartmentService departments, CancellationToken ct) =>
        TypedResults.Ok(await departments.GetAllAsync(ct));

    private static async Task<Results<Created<DepartmentDto>, ValidationProblem, Conflict<string>>> CreateDepartment(
        DepartmentInput input, IDepartmentService departments, CancellationToken ct)
    {
        // Minimal APIs in .NET 9 do not run DataAnnotations validation automatically.
        var validationErrors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), validationErrors, validateAllProperties: true))
        {
            return TypedResults.ValidationProblem(validationErrors
                .GroupBy(e => e.MemberNames.FirstOrDefault() ?? string.Empty)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage ?? "Invalid value.").ToArray()));
        }

        var result = await departments.CreateAsync(input, ct);
        return result.Succeeded
            ? TypedResults.Created($"/api/departments/{result.Value!.Id}", result.Value)
            : TypedResults.Conflict(string.Join(" ", result.Errors.Values));
    }

    private static async Task<Results<NoContent, NotFound, Conflict<string>>> DeleteDepartment(
        int id, IDepartmentService departments, CancellationToken ct)
    {
        var result = await departments.DeleteAsync(id, ct);
        return result.ErrorKind switch
        {
            null => TypedResults.NoContent(),
            ServiceErrorKind.NotFound => TypedResults.NotFound(),
            _ => TypedResults.Conflict(string.Join(" ", result.Errors.Values)),
        };
    }

    private static async Task<Ok<DashboardStats>> GetDashboard(IDashboardService dashboard, CancellationToken ct) =>
        TypedResults.Ok(await dashboard.GetStatsAsync(ct));
}
