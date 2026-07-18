namespace Luoli.Common.Tests.Models;

public class ApiResponseTests
{
    [Fact]
    public void Success_ShouldReturnOkWithData()
    {
        var response = ApiResponse<string>.Success("hello");

        Assert.True(response.Ok);
        Assert.Equal("hello", response.Data);
        Assert.Equal("Success", response.Msg);
        Assert.Equal(ErrorCodes.Success, response.ErrorCode);
    }

    [Fact]
    public void Fail_ShouldReturnNotOkWithErrorCode()
    {
        var response = ApiResponse<string>.Fail(ErrorCodes.NotFound, "Not Found");

        Assert.False(response.Ok);
        Assert.Equal(ErrorCodes.NotFound, response.ErrorCode);
        Assert.Equal("Not Found", response.Msg);
        Assert.Null(response.Data);
    }

    [Fact]
    public void NonGeneric_Success_ShouldReturnOk()
    {
        var response = ApiResponse.Success("OK");

        Assert.True(response.Ok);
        Assert.Equal("OK", response.Msg);
        Assert.Equal(ErrorCodes.Success, response.ErrorCode);
    }

    [Fact]
    public void NonGeneric_Fail_ShouldReturnNotOk()
    {
        var response = ApiResponse.Fail(ErrorCodes.InternalError, "Server Error");

        Assert.False(response.Ok);
        Assert.Equal(ErrorCodes.InternalError, response.ErrorCode);
        Assert.Equal("Server Error", response.Msg);
    }

    [Fact]
    public void Success_ShouldWrapListType()
    {
        var data = new List<string> { "a", "b", "c" };
        var response = ApiResponse<List<string>>.Success(data);

        Assert.True(response.Ok);
        Assert.Equal(3, response.Data!.Count);
    }

    [Fact]
    public void Success_ShouldWrapComplexType()
    {
        var data = new { Name = "Test", Value = 42 };
        var response = ApiResponse<object>.Success(data);

        Assert.True(response.Ok);
        Assert.NotNull(response.Data);
    }
}
