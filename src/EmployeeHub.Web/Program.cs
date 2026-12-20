using System.Reflection;
using System.Threading.RateLimiting;
using EmployeeHub.Web.Data;
using EmployeeHub.Web.Endpoints;
using EmployeeHub.Web.Filters;
using EmployeeHub.Web.Infrastructure;
using EmployeeHub.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------- Data access: EF Core + SQLite (swap UseSqlite for UseSqlServer to change database) ----------
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    // Read the connection string when the context is built, not at startup,
    // so integration tests can point the app at their own database.
    var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

    options.UseSqlite(connectionString)
        .UseSeeding((context, _) => SeedData.Seed(context))
        .UseAsyncSeeding((context, _, ct) => SeedData.SeedAsync(context, ct));
});

// ---------- Application services (dependency injection) ----------
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddSingleton(TimeProvider.System);

// ---------- Web: MVC (controllers + views), Razor Pages and Web API in one app ----------
builder.Services.AddControllersWithViews(options =>
{
    // Global filter: runs for every MVC and API controller action. The order is set here,
    // because Filters.Add<T>() wraps the filter and ignores the filter class's own ordering.
    options.Filters.Add<ModelStateLoggingFilter>(ModelStateLoggingFilter.Order);
});
builder.Services.AddRazorPages();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

// ---------- API documentation (Swagger / OpenAPI) ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EmployeeHub API",
        Version = "v1",
        Description = "REST API for managing employees and departments.",
    });

    var xmlFile = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    options.IncludeXmlComments(xmlFile);
});

// ---------- Rate limiting: 100 API requests per minute per client IP ----------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("api", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Apply pending EF Core migrations (and seed demo data) on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// ---------- HTTP request pipeline ----------
app.UseExceptionHandler("/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRequestTiming();
app.UseHttpsRedirection();

// Swagger is left on in every environment so the API can be explored in a demo deployment.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "EmployeeHub API v1");
    options.DocumentTitle = "EmployeeHub API";
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

// MVC conventional routing: /Departments, /Departments/Details/5, ...
// No default controller, so "/" stays with the Razor Pages dashboard.
app.MapControllerRoute(name: "default", pattern: "{controller}/{action=Index}/{id?}").WithStaticAssets();

// Attribute-routed API controllers (rate limited with [EnableRateLimiting]) and Minimal APIs.
app.MapControllers();
app.MapMinimalApiEndpoints().RequireRateLimiting("api");
app.MapHealthChecks("/health");

app.Run();

/// <summary>Exposed so the integration tests can start the app with WebApplicationFactory.</summary>
public partial class Program;
