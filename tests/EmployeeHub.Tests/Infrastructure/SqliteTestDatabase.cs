using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Data;
using EmployeeHub.Web.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Tests.Infrastructure;

/// <summary>
/// A private in-memory SQLite database per test. Unlike the EF Core InMemory provider it is a
/// real relational database, so unique indexes, foreign keys and SQL translation are exercised.
/// The database lives as long as the connection stays open.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SqliteTestDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    /// <summary>Use a new context for each step so assertions read from the database, not the change tracker.</summary>
    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public async Task<int> AddDepartmentAsync(string name)
    {
        await using var db = CreateContext();
        var department = new Department { Name = name };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        return department.Id;
    }

    public async Task<int> AddEmployeeAsync(
        int departmentId,
        string firstName,
        string lastName,
        decimal salary = 1_000_000,
        DateOnly? hireDate = null,
        bool isActive = true)
    {
        await using var db = CreateContext();
        var employee = new Employee
        {
            FirstName = firstName,
            LastName = lastName,
            Email = $"{firstName}.{lastName}@test.dev".ToLowerInvariant(),
            JobTitle = "Developer",
            Salary = salary,
            HireDate = hireDate ?? new DateOnly(2024, 1, 15),
            IsActive = isActive,
            DepartmentId = departmentId,
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee.Id;
    }

    public static EmployeeInput NewInput(int departmentId, string email = "new.person@test.dev") => new()
    {
        FirstName = "New",
        LastName = "Person",
        Email = email,
        JobTitle = ".NET Developer",
        Salary = 1_200_000,
        HireDate = new DateOnly(2025, 6, 1),
        IsActive = true,
        DepartmentId = departmentId,
    };

    public void Dispose() => _connection.Dispose();
}
