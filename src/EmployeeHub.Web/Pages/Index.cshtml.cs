using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmployeeHub.Web.Pages;

public class IndexModel(IDashboardService dashboard) : PageModel
{
    public DashboardStats Stats { get; private set; } = default!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Stats = await dashboard.GetStatsAsync(cancellationToken);
    }
}
