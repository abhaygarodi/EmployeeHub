using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using EmployeeHub.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeHub.Web.Controllers;

/// <summary>
/// The Departments section is built with ASP.NET Core MVC (controller + views + view models),
/// while the Employees section uses Razor Pages, to show both UI patterns in one app.
/// Routed by convention: /Departments/{action}/{id?}.
/// </summary>
[AutoValidateAntiforgeryToken] // every POST must carry the anti-forgery token the form tag helper adds
[ApiExplorerSettings(IgnoreApi = true)] // returns HTML pages, so keep it out of the Swagger document
public sealed class DepartmentsController(IDepartmentService departments, IEmployeeService employees) : Controller
{
    /// <summary>How many employees the Details page lists before linking to the full list.</summary>
    public const int EmployeePreviewSize = 8;

    // GET /Departments
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await departments.GetAllAsync(cancellationToken));

    // GET /Departments/Details/5
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var department = await departments.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        var people = await employees.GetPagedAsync(
            new EmployeeQuery { DepartmentId = id, Sort = EmployeeSort.Name, PageSize = EmployeePreviewSize },
            cancellationToken);

        return View(new DepartmentDetailsViewModel(department, people.Items, people.TotalCount));
    }

    // GET /Departments/Create
    public IActionResult Create() => View(new DepartmentInput());

    // POST /Departments/Create
    [HttpPost]
    public async Task<IActionResult> Create(DepartmentInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await departments.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        TempData["Success"] = $"Department \"{result.Value!.Name}\" was created.";
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }

    // GET /Departments/Edit/5
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var department = await departments.GetByIdAsync(id, cancellationToken);
        return department is null ? NotFound() : View(DepartmentInput.From(department));
    }

    // POST /Departments/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, DepartmentInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await departments.UpdateAsync(id, input, cancellationToken);
        if (result.ErrorKind == ServiceErrorKind.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }

        TempData["Success"] = $"Department \"{result.Value!.Name}\" was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /Departments/Delete/5 (confirmation page)
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var department = await departments.GetByIdAsync(id, cancellationToken);
        return department is null ? NotFound() : View(department);
    }

    // POST /Departments/Delete/5. Named differently because GET Delete has the same signature.
    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await departments.DeleteAsync(id, cancellationToken);

        switch (result.ErrorKind)
        {
            case null:
                TempData["Success"] = "Department deleted.";
                return RedirectToAction(nameof(Index));
            case ServiceErrorKind.NotFound:
                return NotFound();
            default:
                TempData["Error"] = string.Join(" ", result.Errors.Values);
                return RedirectToAction(nameof(Details), new { id });
        }
    }

    private void AddErrors<T>(ServiceResult<T> result)
    {
        foreach (var (field, message) in result.Errors)
        {
            ModelState.AddModelError(field, message);
        }
    }
}
