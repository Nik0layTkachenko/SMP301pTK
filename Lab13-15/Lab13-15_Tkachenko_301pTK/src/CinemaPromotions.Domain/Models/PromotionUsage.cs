namespace CinemaPromotions.Domain.Models;

public sealed class PromotionUsage
{
    public Guid Id { get; }
    public Guid PromotionId { get; }
    public string CustomerName { get; }
    public Guid? ScreeningId { get; }
    public DateTime UsedAt { get; }

    public PromotionUsage(
        Guid id,
        Guid promotionId,
        string customerName,
        Guid? screeningId,
        DateTime usedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Ідентифікатор використання не може бути порожнім.", nameof(id));
        if (promotionId == Guid.Empty)
            throw new ArgumentException("Ідентифікатор промокоду не може бути порожнім.", nameof(promotionId));
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);

        Id = id;
        PromotionId = promotionId;
        CustomerName = customerName.Trim();
        ScreeningId = screeningId;
        UsedAt = usedAt;
    }
}
