using CinemaPromotions.Domain.Exceptions;
using CinemaPromotions.Domain.Models;

namespace CinemaPromotions.Tests;

public class PromotionDomainTests
{
    [Fact]
    public void CreatePromotion_WithValidParameters_StartsInDraftAndNormalizesCode()
    {
        // Arrange & Act
        var promotion = new Promotion("  cinema15  ", discountPercent: 15, maxUsages: 3);

        // Assert
        Assert.Equal("CINEMA15", promotion.Code);
        Assert.Equal(15, promotion.DiscountPercent);
        Assert.Equal(3, promotion.MaxUsages);
        Assert.Equal(3, promotion.RemainingUsages);
        Assert.Equal(PromotionStatus.Draft, promotion.Status);
        Assert.Empty(promotion.Usages);
    }

    [Theory]
    [InlineData("", 15, 3)]
    [InlineData("AB", 15, 3)]
    [InlineData("PROMO10", 0, 3)]
    [InlineData("PROMO10", 101, 3)]
    [InlineData("PROMO10", 20, 0)]
    [InlineData("PROMO10", 20, -2)]
    public void CreatePromotion_WithInvalidArguments_ThrowsArgumentException(
        string code,
        int discountPercent,
        int maxUsages)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new Promotion(code, discountPercent, maxUsages));
    }

    [Fact]
    public void Redeem_WhenPromotionIsNotActivated_ThrowsDomainRuleViolationAndKeepsState()
    {
        // Arrange
        var promotion = new Promotion("WINTER20", discountPercent: 20, maxUsages: 2);

        // Act & Assert
        var ex = Assert.Throws<DomainRuleViolationException>(() =>
            promotion.Redeem("Олександр Коваль"));

        Assert.Equal("PromotionNotActive", ex.RuleName);
        Assert.Equal(PromotionStatus.Draft, promotion.Status);
        Assert.Equal(0, promotion.UsagesCount);
        Assert.Equal(2, promotion.RemainingUsages);
    }

    [Fact]
    public void Redeem_WhenPromotionIsActive_RecordsUsageAndDecreasesRemainingCount()
    {
        // Arrange
        var promotion = new Promotion("WINTER20", discountPercent: 20, maxUsages: 3);
        promotion.Activate();

        // Act
        PromotionUsage usage = promotion.Redeem("Олександр Коваль");

        // Assert
        Assert.Equal("Олександр Коваль", usage.CustomerName);
        Assert.Equal(1, promotion.UsagesCount);
        Assert.Equal(2, promotion.RemainingUsages);
        Assert.Equal(PromotionStatus.Active, promotion.Status);
    }

    [Fact]
    public void Redeem_WhenLimitIsReached_BecomesExhaustedAndRejectsFurtherUsages()
    {
        // Arrange
        var promotion = new Promotion("IMAX25", discountPercent: 25, maxUsages: 2);
        promotion.Activate();
        promotion.Redeem("Олександр Коваль");
        promotion.Redeem("Марія Бондар");

        // Assert transition to Exhausted
        Assert.Equal(PromotionStatus.Exhausted, promotion.Status);
        Assert.Equal(0, promotion.RemainingUsages);

        // Act & Assert rejection after limit reached
        var ex = Assert.Throws<DomainRuleViolationException>(() =>
            promotion.Redeem("Анна Шевченко"));

        Assert.Equal("PromotionLimitReached", ex.RuleName);
        Assert.Equal(2, promotion.UsagesCount);
        Assert.Equal(PromotionStatus.Exhausted, promotion.Status);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ThrowsDomainRuleViolationException()
    {
        // Arrange
        var promotion = new Promotion("SPRING10", discountPercent: 10, maxUsages: 5);
        promotion.Activate();

        // Act & Assert
        var ex = Assert.Throws<DomainRuleViolationException>(() => promotion.Activate());
        Assert.Equal("PromotionAlreadyActive", ex.RuleName);
        Assert.Equal(PromotionStatus.Active, promotion.Status);
    }
}
