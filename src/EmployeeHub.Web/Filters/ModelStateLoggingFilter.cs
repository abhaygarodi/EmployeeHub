using Microsoft.AspNetCore.Mvc.Filters;

namespace EmployeeHub.Web.Filters;

/// <summary>
/// Global MVC action filter: logs which fields failed model validation, for every controller.
/// Middleware can't do this: it runs before model binding and doesn't know about actions or ModelState.
/// </summary>
public sealed class ModelStateLoggingFilter(ILogger<ModelStateLoggingFilter> logger) : IAsyncActionFilter
{
    /// <summary>
    /// [ApiController] returns 400 for invalid models from a built-in filter with order -2000,
    /// so register this filter with a lower order so it runs first and API failures get logged too.
    /// </summary>
    public const int Order = -3000;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.ModelState.IsValid)
        {
            var invalidFields = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => entry.Key);

            logger.LogInformation(
                "Model validation failed for {Action}: {InvalidFields}",
                context.ActionDescriptor.DisplayName,
                string.Join(", ", invalidFields));
        }

        await next();
    }
}
