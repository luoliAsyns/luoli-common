namespace Luoli.Common.Tests.Models;

public class BusinessExceptionTests
{
    [Fact]
    public void Constructor_ShouldSetErrorCodeAndMessage()
    {
        var ex = new BusinessException(4000, "Test error");

        Assert.Equal(4000, ex.ErrorCode);
        Assert.Equal("Test error", ex.Message);
    }

    [Fact]
    public void Constructor_WithInnerException_ShouldSetAll()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new BusinessException(4001, "outer", inner);

        Assert.Equal(4001, ex.ErrorCode);
        Assert.Equal("outer", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }
}
