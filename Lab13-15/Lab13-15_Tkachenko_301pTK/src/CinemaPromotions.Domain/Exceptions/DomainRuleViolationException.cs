namespace CinemaPromotions.Domain.Exceptions;

public sealed class DomainRuleViolationException : InvalidOperationException
{
    public string RuleName { get; }
    public Guid? PromotionId { get; }

    public DomainRuleViolationException(
        string ruleName,
        string message,
        Guid? promotionId = null)
        : base(message)
    {
        RuleName = ruleName;
        PromotionId = promotionId;
    }
}
