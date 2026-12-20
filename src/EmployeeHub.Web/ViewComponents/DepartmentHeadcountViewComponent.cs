using EmployeeHub.Web.Services;
using EmployeeHub.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeHub.Web.ViewComponents;

/// <summary>
/// A reusable widget that loads its own data, unlike a partial view, which only renders data it is given.
/// Used by the dashboard (a Razor Page) and by Departments/Index (an MVC view) as
/// <c>&lt;vc:department-headcount /&gt;</c>.
/// </summary>
public sealed class DepartmentHeadcountViewComponent(IDepartmentService departments) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string title = "Active headcount by department")
    {
        var headcount = await departments.GetHeadcountAsync(HttpContext.RequestAborted);
        return View(new HeadcountWidgetModel(title, headcount));
    }
}
