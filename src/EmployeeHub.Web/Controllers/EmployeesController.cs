using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmployeeHub.Web.Controllers;

/// <summary>CRUD endpoints for employees.</summary>
[ApiController]
[Route("api/employees")]
[EnableRateLimiting("api")]
public sealed class EmployeesController(IEmployeeService employees) : ControllerBase
{
    /// <summary>Lists employees with optional search, department filter, sorting and paging.</summary>
    /// <response code="200">A page of employees.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<EmployeeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetEmployees([FromQuery] EmployeeQuery query, CancellationToken cancellationToken) =>
        Ok(await employees.GetPagedAsync(query, cancellationToken));

    /// <summary>Gets a single employee by id.</summary>
    /// <response code="200">The employee.</response>
    /// <response code="404">No employee has this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDto>> GetEmployee(int id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetByIdAsync(id, cancellationToken);
        return employee is null ? NotFound() : Ok(employee);
    }

    /// <summary>Creates an employee.</summary>
    /// <response code="201">Created; the Location header points to the new employee.</response>
    /// <response code="400">The input failed validation.</response>
    /// <response code="409">Another employee already uses this email.</response>
    [HttpPost]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> CreateEmployee(EmployeeInput input, CancellationToken cancellationToken)
    {
        var result = await employees.CreateAsync(input, cancellationToken);

        return result.Succeeded
            ? CreatedAtAction(nameof(GetEmployee), new { id = result.Value!.Id }, result.Value)
            : ToErrorResponse(result);
    }

    /// <summary>Replaces an employee's details.</summary>
    /// <response code="200">The updated employee.</response>
    /// <response code="400">The input failed validation.</response>
    /// <response code="404">No employee has this id.</response>
    /// <response code="409">Another employee already uses this email.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> UpdateEmployee(int id, EmployeeInput input, CancellationToken cancellationToken)
    {
        var result = await employees.UpdateAsync(id, input, cancellationToken);
        return result.Succeeded ? Ok(result.Value) : ToErrorResponse(result);
    }

    /// <summary>Deletes an employee.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">No employee has this id.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEmployee(int id, CancellationToken cancellationToken) =>
        await employees.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();

    private ActionResult ToErrorResponse<T>(ServiceResult<T> result)
    {
        switch (result.ErrorKind)
        {
            case ServiceErrorKind.NotFound:
                return NotFound();
            case ServiceErrorKind.Conflict:
                return Problem(
                    title: "Conflict",
                    detail: string.Join(" ", result.Errors.Values),
                    statusCode: StatusCodes.Status409Conflict);
            default:
                foreach (var (field, message) in result.Errors)
                {
                    ModelState.AddModelError(field, message);
                }

                return ValidationProblem(ModelState);
        }
    }
}
