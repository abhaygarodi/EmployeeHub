using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EmployeeHub.Web.Pages.Employees;

/// <summary>Helpers shared by the Create and Edit pages.</summary>
internal static class EmployeeFormSupport
{
    public const string DepartmentsKey = "Departments";

    public static async Task LoadDepartmentsAsync(ViewDataDictionary viewData, IDepartmentService departments, int selectedId, CancellationToken ct)
    {
        var all = await departments.GetAllAsync(ct);
        viewData[DepartmentsKey] = new SelectList(all, nameof(DepartmentDto.Id), nameof(DepartmentDto.Name), selectedId);
    }

    /// <summary>Shows business-rule errors from the service next to the matching form field.</summary>
    public static void AddServiceErrors(this ModelStateDictionary modelState, IReadOnlyDictionary<string, string> errors, string prefix)
    {
        foreach (var (field, message) in errors)
        {
            modelState.AddModelError($"{prefix}.{field}", message);
        }
    }
}
