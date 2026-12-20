using EmployeeHub.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeHub.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(department =>
        {
            department.Property(d => d.Name).HasMaxLength(80).IsRequired();
            department.Property(d => d.Description).HasMaxLength(250);
            department.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<Employee>(employee =>
        {
            employee.Property(e => e.FirstName).HasMaxLength(50).IsRequired();
            employee.Property(e => e.LastName).HasMaxLength(50).IsRequired();
            employee.Property(e => e.Email).HasMaxLength(120).IsRequired();
            employee.Property(e => e.JobTitle).HasMaxLength(80).IsRequired();
            employee.Property(e => e.Salary).HasPrecision(18, 2);
            employee.HasIndex(e => e.Email).IsUnique();
            employee.HasIndex(e => e.LastName);

            // A department that still has people in it cannot be deleted.
            employee.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditTimestamps()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
            }
        }
    }
}
