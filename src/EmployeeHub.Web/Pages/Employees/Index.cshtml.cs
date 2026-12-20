using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmployeeHub.Web.Pages.Employees;

public class IndexModel(IEmployeeService employees, IDepartmentService departments) : PageModel
{
    private const int PageSize = 10;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? DepartmentId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    // Not called "Page": that name is reserved by Razor Pages routing.
    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public PagedResult<EmployeeDto> Result { get; private set; } = PagedResult<EmployeeDto>.Empty;

    public SelectList DepartmentOptions { get; private set; } = default!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var query = new EmployeeQuery
        {
            Search = Search,
            DepartmentId = DepartmentId,
            Sort = Sort,
            Page = PageNumber,
            PageSize = PageSize,
        };

        Result = await employees.GetPagedAsync(query, cancellationToken);
        DepartmentOptions = new SelectList(
            await departments.GetAllAsync(cancellationToken),
            nameof(DepartmentDto.Id),
            nameof(DepartmentDto.Name),
            DepartmentId);
    }

    private string CurrentSort => string.IsNullOrEmpty(Sort) ? EmployeeSort.Name : Sort;

    /// <summary>Clicking a column header sorts by it; clicking it again flips the direction.</summary>
    public string NextSort(string column) =>
        CurrentSort == column ? column + EmployeeSort.DescendingSuffix : column;

    public string SortArrow(string column) =>
        CurrentSort == column ? "▲" : CurrentSort == column + EmployeeSort.DescendingSuffix ? "▼" : string.Empty;

    /// <summary>Query-string values for links, so filters survive sorting and paging.</summary>
    public Dictionary<string, string> LinkValues(string? sort = null, int pageNumber = 1)
    {
        var values = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Search)) values["search"] = Search;
        if (DepartmentId is int departmentId) values["departmentId"] = departmentId.ToString();
        if (!string.IsNullOrEmpty(sort ?? Sort)) values["sort"] = sort ?? Sort!;
        if (pageNumber > 1) values["pageNumber"] = pageNumber.ToString();
        return values;
    }
}
