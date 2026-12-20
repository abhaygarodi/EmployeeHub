using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmployeeHub.Web.Pages.Employees;

public class DeleteModel(IEmployeeService employees) : PageModel
{
    public EmployeeDto Employee { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        Employee = employee;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        if (employee is null || !await employees.DeleteAsync(id, cancellationToken))
        {
            TempData["Error"] = "That employee no longer exists.";
            return RedirectToPage("Index");
        }

        TempData["Success"] = $"{employee.FullName} was deleted.";
        return RedirectToPage("Index");
    }
}
