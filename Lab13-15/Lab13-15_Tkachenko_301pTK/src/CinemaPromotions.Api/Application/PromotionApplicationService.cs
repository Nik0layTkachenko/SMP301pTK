using CinemaPromotions.Api.Contracts;
using CinemaPromotions.Api.Persistence;
using CinemaPromotions.Domain.Exceptions;
using CinemaPromotions.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaPromotions.Api.Application;

// Прикладний сервіс: поєднує HTTP-запити, доменні правила Promotion та збереження у SQLite
public sealed class PromotionApplicationService(
    CinemaPromotionsDbContext db,
    ILogger<PromotionApplicationService> logger)
{
    public async Task<IReadOnlyList<PromotionResponse>> GetAllAsync(
        PromotionStatus? status,
        CancellationToken cancellationToken)
    {
        IQueryable<PromotionRow> query = db.Promotions
            .AsNoTracking()
            .Include(p => p.Usages);

        if (status.HasValue)
        {
            string statusFilter = status.Value.ToString();
            query = query.Where(p => p.Status == statusFilter);
        }

        List<PromotionRow> rows = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        return rows.Select(PromotionResponse.FromRow).ToList();
    }

    public async Task<PromotionResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        PromotionRow? row = await db.Promotions
            .AsNoTracking()
            .Include(p => p.Usages)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return row is null ? null : PromotionResponse.FromRow(row);
    }

    public async Task<PromotionResponse> CreateAsync(
        CreatePromotionRequest request,
        CancellationToken cancellationToken)
    {
        // Валідація вхідних даних та створення доменного об'єкта Promotion
        var domainPromotion = new Promotion(
            code: request.Code,
            discountPercent: request.DiscountPercent,
            maxUsages: request.MaxUsages,
            screeningId: request.ScreeningId);

        bool codeExists = await db.Promotions
            .AnyAsync(p => p.Code == domainPromotion.Code, cancellationToken);

        if (codeExists)
        {
            throw new DomainRuleViolationException(
                ruleName: "DuplicatePromotionCode",
                message: $"Промокод із кодом "{domainPromotion.Code}" уже існує.");
        }

        var row = new PromotionRow
        {
            Id = domainPromotion.Id,
            Code = domainPromotion.Code,
            DiscountPercent = domainPromotion.DiscountPercent,
            MaxUsages = domainPromotion.MaxUsages,
            ScreeningId = domainPromotion.ScreeningId,
            Status = domainPromotion.Status.ToString(),
            CreatedAt = domainPromotion.CreatedAt
        };

        db.Promotions.Add(row);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Створено промокод {PromotionId} ({Code}), знижка {DiscountPercent}%, ліміт {MaxUsages}",
            row.Id,
            row.Code,
            row.DiscountPercent,
            row.MaxUsages);

        return PromotionResponse.FromRow(row);
    }

    public async Task<PromotionResponse> ActivateAsync(Guid id, CancellationToken cancellationToken)
    {
        PromotionRow row = await db.Promotions
            .Include(p => p.Usages)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Промокод із ідентифікатором {id} не знайдено.");

        Promotion domainPromotion = MapToDomain(row);
        domainPromotion.Activate();

        row.Status = domainPromotion.Status.ToString();
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Промокод {PromotionId} ({Code}) переведено у статус Active", row.Id, row.Code);

        return PromotionResponse.FromRow(row);
    }

    public async Task<PromotionUsageResponse> RedeemAsync(
        Guid id,
        RedeemPromotionRequest request,
        CancellationToken cancellationToken)
    {
        PromotionRow row = await db.Promotions
            .Include(p => p.Usages)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Промокод із ідентифікатором {id} не знайдено.");

        Promotion domainPromotion = MapToDomain(row);

        // Перевірка доменних правил (чи активований промокод і чи не вичерпано ліміт)
        PromotionUsage domainUsage = domainPromotion.Redeem(request.CustomerName, request.ScreeningId);

        var usageRow = new PromotionUsageRow
        {
            Id = domainUsage.Id,
            PromotionRowId = row.Id,
            CustomerName = domainUsage.CustomerName,
            ScreeningId = domainUsage.ScreeningId,
            UsedAt = domainUsage.UsedAt
        };

        db.PromotionUsages.Add(usageRow);
        row.Status = domainPromotion.Status.ToString();

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Промокод {Code} використано клієнтом {CustomerName}. Залишилось використань: {RemainingUsages}",
            row.Code,
            usageRow.CustomerName,
            domainPromotion.RemainingUsages);

        return PromotionUsageResponse.FromRow(usageRow);
    }

    private static Promotion MapToDomain(PromotionRow row)
    {
        var status = Enum.Parse<PromotionStatus>(row.Status, ignoreCase: true);
        var usages = row.Usages.Select(u => new PromotionUsage(
            u.Id,
            u.PromotionRowId,
            u.CustomerName,
            u.ScreeningId,
            u.UsedAt));

        return Promotion.Restore(
            id: row.Id,
            code: row.Code,
            discountPercent: row.DiscountPercent,
            maxUsages: row.MaxUsages,
            screeningId: row.ScreeningId,
            status: status,
            createdAt: row.CreatedAt,
            usages: usages);
    }
}
