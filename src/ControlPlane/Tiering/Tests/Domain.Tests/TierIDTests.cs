using Tiering.Domain.ValueObjcts;

namespace Domain.Tests;

public sealed class TierIDTests
{
    [Fact]
    public void Constructor_WithValidGuid_ShouldPreserveValue()
    {
        // Arrange
        var value = Guid.NewGuid();

        // Act
        var tierId = new TierID(value);

        // Assert
        Assert.Equal(value, tierId.Value);
    }

    [Fact]
    public void Constructor_WithEmptyGuid_ShouldThrowArgumentException()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new TierID(Guid.Empty));

        // Assert
        Assert.Equal("value", exception.ParamName);
        Assert.Equal("Tier ID cannot be empty. (Parameter 'value')", exception.Message);
    }
}
