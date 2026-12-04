namespace CinemaPromotions.Api.Persistence;

// Таблиця Promotions (один PromotionRow -> багато PromotionUsageRow)
public sealed class PromotionRow
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public int DiscountPercent { get; set; }
    public int MaxUsages { get; set; }
    public Guid? ScreeningId { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime CreatedAt { get; set; }

    public List<PromotionUsageRow> Usages { get; set; } = [];
}
