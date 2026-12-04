using CinemaPromotions.Api.Persistence;

namespace CinemaPromotions.Api.Contracts;

public sealed record CreatePromotionRequest(
    string Code,
    int DiscountPercent,
    int MaxUsages,
    Guid? ScreeningId = null);

public sealed record RedeemPromotionRequest(
    string CustomerName,
    Guid? ScreeningId = null);

public sealed record PromotionUsageResponse(
    Guid Id,
    Guid PromotionId,
    string CustomerName,
    Guid? ScreeningId,
    DateTime UsedAt)
{
    public static PromotionUsageResponse FromRow(PromotionUsageRow row) =>
        new(row.Id, row.PromotionRowId, row.CustomerName, row.ScreeningId, row.UsedAt);
}

public sealed record PromotionResponse(
    Guid Id,
    string Code,
    int DiscountPercent,
    int MaxUsages,
    int UsagesCount,
    int RemainingUsages,
    Guid? ScreeningId,
    string Status,
    DateTime CreatedAt,
    IReadOnlyList<PromotionUsageResponse> Usages)
{
    public static PromotionResponse FromRow(PromotionRow row)
    {
        var usages = row.Usages
            .OrderBy(u => u.UsedAt)
            .Select(PromotionUsageResponse.FromRow)
            .ToList();

        return new PromotionResponse(
            Id: row.Id,
            Code: row.Code,
            DiscountPercent: row.DiscountPercent,
            MaxUsages: row.MaxUsages,
            UsagesCount: usages.Count,
            RemainingUsages: Math.Max(0, row.MaxUsages - usages.Count),
            ScreeningId: row.ScreeningId,
            Status: row.Status,
            CreatedAt: row.CreatedAt,
            Usages: usages);
    }
}
