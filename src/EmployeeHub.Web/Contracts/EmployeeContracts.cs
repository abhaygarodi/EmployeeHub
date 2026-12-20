using System.ComponentModel.DataAnnotations;
using EmployeeHub.Web.Validation;

namespace EmployeeHub.Web.Contracts;

/// <summary>An employee as returned by the API and shown in the UI.</summary>
public sealed record EmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string JobTitle,
    decimal Salary,
    DateOnly HireDate,
    bool IsActive,
    int DepartmentId,
    string DepartmentName);

/// <summary>Data needed to create or update an employee. Shared by the Razor forms and the REST API.</summary>
public sealed class EmployeeInput
{
    [Required, StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(80)]
    [Display(Name = "Job title")]
    public string JobTitle { get; set; } = string.Empty;

    /// <summary>Annual salary.</summary>
    [Range(typeof(decimal), "10000", "50000000", ErrorMessage = "Salary must be between 10,000 and 50,000,000.")]
    public decimal Salary { get; set; }

    [NotInFuture]
    [Display(Name = "Hire date")]
    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    public static EmployeeInput From(EmployeeDto employee) => new()
    {
        FirstName = employee.FirstName,
        LastName = employee.LastName,
        Email = employee.Email,
        JobTitle = employee.JobTitle,
        Salary = employee.Salary,
        HireDate = employee.HireDate,
        IsActive = employee.IsActive,
        DepartmentId = employee.DepartmentId,
    };
}

/// <summary>Search, filter, sort and paging options for the employee list.</summary>
public sealed class EmployeeQuery
{
    public const int MaxPageSize = 100;

    /// <summary>Matches first name, last name, email or job title.</summary>
    public string? Search { get; set; }

    public int? DepartmentId { get; set; }

    /// <summary>name, department, salary or hireDate; add "_desc" for descending order.</summary>
    public string? Sort { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}

public static class EmployeeSort
{
    public const string Name = "name";
    public const string Department = "department";
    public const string Salary = "salary";
    public const string HireDate = "hireDate";
    public const string DescendingSuffix = "_desc";
}
