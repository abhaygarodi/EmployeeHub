using EmployeeHub.Web.Contracts;
using EmployeeHub.Web.Controllers;
using EmployeeHub.Web.Services;
using EmployeeHub.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace EmployeeHub.Tests.Controllers;

/// <summary>
/// Unit tests for the MVC controller. The services are mocked with Moq, so these tests check
/// only the controller's own decisions: which view or redirect it returns, and what goes into ModelState and TempData.
/// </summary>
public sealed class DepartmentsControllerTests
{
    private readonly Mock<IDepartmentService> _departments = new();
    private readonly Mock<IEmployeeService> _employees = new();
    private readonly DepartmentsController _controller;

    public DepartmentsControllerTests()
    {
        _controller = new DepartmentsController(_departments.Object, _employees.Object)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>()),
        };
    }

    private static DepartmentDto Engineering(int employeeCount = 2) =>
        new(7, "Engineering", "Builds things", employeeCount, 1_500_000m);

    [Fact]
    public async Task Index_returns_view_with_all_departments()
    {
        IReadOnlyList<DepartmentDto> all = [Engineering()];
        _departments.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(all);

        var result = await _controller.Index(CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(all, view.Model);
    }

    [Fact]
    public async Task Details_returns_404_for_unknown_department()
    {
        _departments.Setup(s => s.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((DepartmentDto?)null);

        var result = await _controller.Details(99, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_builds_view_model_with_a_preview_of_the_department_employees()
    {
        _departments.Setup(s => s.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Engineering());
        _employees
            .Setup(s => s.GetPagedAsync(
                It.Is<EmployeeQuery>(q => q.DepartmentId == 7 && q.PageSize == DepartmentsController.EmployeePreviewSize),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<EmployeeDto>([], 1, DepartmentsController.EmployeePreviewSize, 12));

        var result = await _controller.Details(7, CancellationToken.None);

        var model = Assert.IsType<DepartmentDetailsViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Engineering", model.Department.Name);
        Assert.Equal(12, model.TotalEmployees);
        Assert.True(model.HasMoreEmployees);
    }

    [Fact]
    public async Task Create_post_with_invalid_model_redisplays_form_without_calling_the_service()
    {
        var input = new DepartmentInput();
        _controller.ModelState.AddModelError(nameof(DepartmentInput.Name), "Required");

        var result = await _controller.Create(input, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(input, view.Model);
        _departments.Verify(s => s.CreateAsync(It.IsAny<DepartmentInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_post_success_redirects_to_details_with_a_flash_message()
    {
        var input = new DepartmentInput { Name = "Legal" };
        _departments
            .Setup(s => s.CreateAsync(input, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<DepartmentDto>.Success(new DepartmentDto(42, "Legal", null, 0, null)));

        var result = await _controller.Create(input, CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DepartmentsController.Details), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues!["id"]);
        Assert.Contains("Legal", (string)_controller.TempData["Success"]!);
    }

    [Fact]
    public async Task Create_post_conflict_shows_the_error_next_to_the_name_field()
    {
        _departments
            .Setup(s => s.CreateAsync(It.IsAny<DepartmentInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<DepartmentDto>.Conflict(nameof(DepartmentInput.Name), "Already exists."));

        var result = await _controller.Create(new DepartmentInput { Name = "Engineering" }, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.Equal("Already exists.", _controller.ModelState[nameof(DepartmentInput.Name)]!.Errors.Single().ErrorMessage);
    }

    [Fact]
    public async Task Edit_get_prefills_the_form_from_the_department()
    {
        _departments.Setup(s => s.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Engineering());

        var result = await _controller.Edit(7, CancellationToken.None);

        var model = Assert.IsType<DepartmentInput>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Engineering", model.Name);
        Assert.Equal("Builds things", model.Description);
    }

    [Fact]
    public async Task Delete_post_that_is_refused_redirects_back_to_details_with_the_reason()
    {
        _departments
            .Setup(s => s.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<bool>.Conflict("Id", "Engineering still has employees."));

        var result = await _controller.DeleteConfirmed(7, CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DepartmentsController.Details), redirect.ActionName);
        Assert.Equal("Engineering still has employees.", _controller.TempData["Error"]);
    }

    [Fact]
    public async Task Delete_post_success_redirects_to_index()
    {
        _departments.Setup(s => s.DeleteAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(ServiceResult<bool>.Success(true));

        var result = await _controller.DeleteConfirmed(7, CancellationToken.None);

        Assert.Equal(nameof(DepartmentsController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
    }
}
