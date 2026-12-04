namespace CinemaPromotions.Api.Persistence;

// Таблиця PromotionUsages із зовнішнім ключем PromotionRowId (FK)
public sealed class PromotionUsageRow
{
    public Guid Id { get; set; }
    public Guid PromotionRowId { get; set; }
    public PromotionRow? Promotion { get; set; }

    public string CustomerName { get; set; } = "";
    public Guid? ScreeningId { get; set; }
    public DateTime UsedAt { get; set; }
}
