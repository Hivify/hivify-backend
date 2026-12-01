using SharedKernel.ValueObjects;
using Tiering.Domain.Entities;
using Tiering.Domain.Enums;

namespace Domain.Tests;

public sealed class TierTests
{
    private static Tier CreateTier()
    {
        return Tier.Create(
            new Name("Standard"),
            new IntNumber(100),
            new IntNumber(5));
    }

    [Fact]
    public void Create_ShouldInitializeTierAsActive()
    {
        // Arrange
        var tierName = new Name("Premium");
        var maxMembers = new IntNumber(250);
        var maxAdministrators = new IntNumber(10);

        // Act
        var tier = Tier.Create(
            tierName,
            maxMembers,
            maxAdministrators);

        // Assert
        Assert.NotEqual(Guid.Empty, tier.Id.Value);
        Assert.Equal(tierName, tier.TierName);
        Assert.Equal(maxMembers, tier.MaxMembers);
        Assert.Equal(maxAdministrators, tier.MaxAdministrators);
        Assert.Equal(TierStatus.Active, tier.Status);
    }

    [Fact]
    public void UpdateLimits_ShouldUpdateMemberAndAdministratorLimits()
    {
        // Arrange
        var tier = CreateTier();
        var maxMembers = new IntNumber(500);
        var maxAdministrators = new IntNumber(20);

        // Act
        tier.UpdateLimits(maxMembers, maxAdministrators);

        // Assert
        Assert.Equal(maxMembers, tier.MaxMembers);
        Assert.Equal(maxAdministrators, tier.MaxAdministrators);
    }

    [Fact]
    public void Deactivate_ShouldSetStatusToInactive()
    {
        // Arrange
        var tier = CreateTier();

        // Act
        tier.Deactivate();

        // Assert
        Assert.Equal(TierStatus.Inactive, tier.Status);
    }

    [Fact]
    public void Activate_WhenInactive_ShouldSetStatusToActive()
    {
        // Arrange
        var tier = CreateTier();
        tier.Deactivate();

        // Act
        tier.Activate();

        // Assert
        Assert.Equal(TierStatus.Active, tier.Status);
    }
}
