namespace Luoli.Common.Tests.Models;

public class ErrorCodesTests
{
    [Theory]
    [InlineData(ErrorCodes.Success, "Success")]
    [InlineData(ErrorCodes.ValidationError, "Validation Error")]
    [InlineData(ErrorCodes.BadRequest, "Bad Request")]
    [InlineData(ErrorCodes.NotFound, "Not Found")]
    [InlineData(ErrorCodes.InternalError, "Internal Server Error")]
    [InlineData(ErrorCodes.ServiceUnavailable, "Service Unavailable")]
    [InlineData(ErrorCodes.Unknown, "Unknown Error")]
    public void GetMessage_ShouldReturnCorrectMessage(int code, string expected)
    {
        Assert.Equal(expected, ErrorCodes.GetMessage(code));
    }

    [Theory]
    [InlineData(4000)]
    [InlineData(5000)]
    [InlineData(8999)]
    public void GetMessage_BusinessRange_ShouldReturnBusinessError(int code)
    {
        Assert.Equal("Business Error", ErrorCodes.GetMessage(code));
    }

    [Fact]
    public void ErrorCodes_ShouldHaveCorrectValues()
    {
        Assert.Equal(0, ErrorCodes.Success);
        Assert.Equal(1000, ErrorCodes.ValidationError);
        Assert.Equal(2000, ErrorCodes.InternalError);
        Assert.Equal(9999, ErrorCodes.Unknown);
    }
}
