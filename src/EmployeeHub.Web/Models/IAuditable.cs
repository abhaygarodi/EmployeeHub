namespace EmployeeHub.Web.Models;

/// <summary>Entities whose timestamps are filled in automatically by <see cref="Data.AppDbContext"/>.</summary>
public interface IAuditable
{
    DateTime CreatedAtUtc { get; set; }

    DateTime? UpdatedAtUtc { get; set; }
}
