using EmployeeHub.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Web.Data;

/// <summary>
/// Demo data, applied through EF Core 9's UseSeeding / UseAsyncSeeding hooks
/// so it runs once, right after the database is created or migrated.
/// </summary>
public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var db = (AppDbContext)context;
        if (db.Departments.Any())
        {
            return;
        }

        db.Departments.AddRange(BuildDepartments());
        db.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var db = (AppDbContext)context;
        if (await db.Departments.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Departments.AddRange(BuildDepartments());
        await db.SaveChangesAsync(cancellationToken);
    }

    private static List<Department> BuildDepartments()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Employee Person(string first, string last, string title, decimal salary, int daysAgo, bool active = true) => new()
        {
            FirstName = first,
            LastName = last,
            Email = $"{first}.{last}@employeehub.dev".ToLowerInvariant(),
            JobTitle = title,
            Salary = salary,
            HireDate = today.AddDays(-daysAgo),
            IsActive = active,
        };

        return
        [
            new Department
            {
                Name = "Engineering",
                Description = "Builds and runs the product platform.",
                Employees =
                [
                    Person("Aarav", "Sharma", "Principal Engineer", 3_400_000, 2210),
                    Person("Maya", "Fernandes", "Senior .NET Developer", 2_450_000, 1460),
                    Person("Daniel", "Okafor", ".NET Developer", 1_550_000, 640),
                    Person("Sneha", "Iyer", "Frontend Developer", 1_400_000, 410),
                    Person("Lucas", "Martin", "DevOps Engineer", 1_900_000, 75),
                    Person("Priya", "Nair", "Junior .NET Developer", 850_000, 30),
                ],
            },
            new Department
            {
                Name = "Quality Assurance",
                Description = "Test automation and release quality.",
                Employees =
                [
                    Person("Rohan", "Mehta", "QA Lead", 1_800_000, 1580),
                    Person("Elena", "Petrova", "SDET", 1_250_000, 520),
                    Person("Kabir", "Singh", "QA Analyst", 780_000, 45),
                ],
            },
            new Department
            {
                Name = "Human Resources",
                Description = "Hiring, onboarding and people operations.",
                Employees =
                [
                    Person("Ananya", "Gupta", "HR Manager", 1_600_000, 1900),
                    Person("Grace", "Kim", "Talent Acquisition Specialist", 900_000, 300),
                    Person("Vikram", "Rao", "HR Generalist", 720_000, 880, active: false),
                ],
            },
            new Department
            {
                Name = "Sales",
                Description = "New business and account management.",
                Employees =
                [
                    Person("Omar", "Haddad", "Sales Director", 2_900_000, 2500),
                    Person("Isha", "Patel", "Account Executive", 1_100_000, 700),
                    Person("Noah", "Williams", "Sales Development Rep", 650_000, 60),
                    Person("Divya", "Reddy", "Account Manager", 1_200_000, 950),
                ],
            },
            new Department
            {
                Name = "Finance",
                Description = "Accounting, payroll and planning.",
                Employees =
                [
                    Person("Arjun", "Kapoor", "Finance Manager", 2_200_000, 1720),
                    Person("Sofia", "Rossi", "Financial Analyst", 1_150_000, 380),
                ],
            },
        ];
    }
}
