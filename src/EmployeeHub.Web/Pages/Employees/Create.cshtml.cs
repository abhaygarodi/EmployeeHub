using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmployeeHub.Web.Pages.Employees;

public class CreateModel(IEmployeeService employees, IDepartmentService departments) : PageModel
{
    [BindProperty]
    public EmployeeInput Input { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        await EmployeeFormSupport.LoadDepartmentsAsync(ViewData, departments, Input.DepartmentId, cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await employees.CreateAsync(Input, cancellationToken);
            if (result.Succeeded)
            {
                TempData["Success"] = $"{result.Value!.FullName} was added.";
                return RedirectToPage("Details", new { id = result.Value.Id });
            }

            ModelState.AddServiceErrors(result.Errors, nameof(Input));
        }

        await EmployeeFormSupport.LoadDepartmentsAsync(ViewData, departments, Input.DepartmentId, cancellationToken);
        return Page();
    }
}
