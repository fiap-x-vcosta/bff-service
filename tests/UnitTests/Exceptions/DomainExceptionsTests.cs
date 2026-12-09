using Domain.Exceptions;

namespace UnitTests.Exceptions;

public sealed class DomainExceptionsTests
{
    [Fact]
    public void BusinessRuleException_KeepsMessage()
    {
        // Arrange / Act
        var ex = new BusinessRuleException("regra");

        // Assert
        Assert.Equal("regra", ex.Message);
    }

    [Fact]
    public void DomainNotFoundException_KeepsMessage()
    {
        // Arrange / Act
        var ex = new DomainNotFoundException("sumiu");

        // Assert
        Assert.Equal("sumiu", ex.Message);
    }
}
