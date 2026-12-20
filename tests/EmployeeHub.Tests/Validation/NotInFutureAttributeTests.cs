using EmployeeHub.Web.Validation;

namespace EmployeeHub.Tests.Validation;

public sealed class NotInFutureAttributeTests
{
    private readonly NotInFutureAttribute _attribute = new();

    [Theory]
    [InlineData(-365)]
    [InlineData(-1)]
    [InlineData(0)]
    public void Accepts_today_and_past_dates(int offsetDays)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(offsetDays);

        Assert.True(_attribute.IsValid(date));
    }

    [Fact]
    public void Rejects_future_dates()
    {
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        Assert.False(_attribute.IsValid(tomorrow));
    }

    [Fact]
    public void Formats_message_with_the_field_name()
    {
        Assert.Equal("Hire date cannot be in the future.", _attribute.FormatErrorMessage("Hire date"));
    }
}
