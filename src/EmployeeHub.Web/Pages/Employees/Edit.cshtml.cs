using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmployeeHub.Web.Pages.Employees;

public class EditModel(IEmployeeService employees, IDepartmentService departments) : PageModel
{
    [BindProperty]
    public EmployeeInput Input { get; set; } = new();

    public string EmployeeName { get; private set; } = string.Empty;

    public int EmployeeId { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        Input = EmployeeInput.From(employee);
        EmployeeName = employee.FullName;
        EmployeeId = id;
        await EmployeeFormSupport.LoadDepartmentsAsync(ViewData, departments, Input.DepartmentId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await employees.UpdateAsync(id, Input, cancellationToken);
            if (result.ErrorKind == ServiceErrorKind.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = $"{result.Value!.FullName} was updated.";
                return RedirectToPage("Details", new { id });
            }

            ModelState.AddServiceErrors(result.Errors, nameof(Input));
        }

        EmployeeName = $"{Input.FirstName} {Input.LastName}";
        EmployeeId = id;
        await EmployeeFormSupport.LoadDepartmentsAsync(ViewData, departments, Input.DepartmentId, cancellationToken);
        return Page();
    }
}
