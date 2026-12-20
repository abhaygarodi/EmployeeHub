using System.ComponentModel.DataAnnotations;

namespace EmployeeHub.Web.Validation;

/// <summary>Custom validation attribute: a <see cref="DateOnly"/> must be today or earlier.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NotInFutureAttribute : ValidationAttribute
{
    public NotInFutureAttribute()
        : base("{0} cannot be in the future.")
    {
    }

    public override bool IsValid(object? value) =>
        value is not DateOnly date || date <= DateOnly.FromDateTime(DateTime.UtcNow);
}
