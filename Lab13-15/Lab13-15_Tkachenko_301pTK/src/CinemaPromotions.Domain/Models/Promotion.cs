using CinemaPromotions.Domain.Exceptions;

namespace CinemaPromotions.Domain.Models;

// Доменна сутність промокоду для кіносеансів з інкапсульованими правилами (Варіант 4)
public sealed class Promotion
{
    private readonly List<PromotionUsage> _usages = new();

    public Guid Id { get; }
    public string Code { get; }
    public int DiscountPercent { get; }
    public int MaxUsages { get; }
    public Guid? ScreeningId { get; }
    public PromotionStatus Status { get; private set; }
    public DateTime CreatedAt { get; }

    public IReadOnlyCollection<PromotionUsage> Usages => _usages.AsReadOnly();
    public int UsagesCount => _usages.Count;
    public int RemainingUsages => Math.Max(0, MaxUsages - _usages.Count);

    public Promotion(
        string code,
        int discountPercent,
        int maxUsages,
        Guid? screeningId = null)
        : this(Guid.NewGuid(), code, discountPercent, maxUsages, screeningId, PromotionStatus.Draft, DateTime.UtcNow, [])
    {
    }

    private Promotion(
        Guid id,
        string code,
        int discountPercent,
        int maxUsages,
        Guid? screeningId,
        PromotionStatus status,
        DateTime createdAt,
        IEnumerable<PromotionUsage> existingUsages)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Ідентифікатор промокоду не може бути порожнім.", nameof(id));

        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        string normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length < 3 || normalizedCode.Length > 32)
            throw new ArgumentException("Код промокоду повинен містити від 3 до 32 символів.", nameof(code));

        if (discountPercent < 1 || discountPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(discountPercent), "Відсоток знижки має бути в межах від 1 до 100.");

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxUsages);

        Id = id;
        Code = normalizedCode;
        DiscountPercent = discountPercent;
        MaxUsages = maxUsages;
        ScreeningId = screeningId;
        Status = status;
        CreatedAt = createdAt;
        _usages.AddRange(existingUsages);
    }

    // Фабричний метод відновлення доменного об'єкта із запису БД без відкриття public set
    public static Promotion Restore(
        Guid id,
        string code,
        int discountPercent,
        int maxUsages,
        Guid? screeningId,
        PromotionStatus status,
        DateTime createdAt,
        IEnumerable<PromotionUsage> usages)
    {
        return new Promotion(id, code, discountPercent, maxUsages, screeningId, status, createdAt, usages);
    }

    // Бізнес-операція активації промокоду
    public void Activate()
    {
        if (Status == PromotionStatus.Active)
        {
            throw new DomainRuleViolationException(
                ruleName: "PromotionAlreadyActive",
                message: $"Промокод "{Code}" уже активовано.",
                promotionId: Id);
        }

        if (Status == PromotionStatus.Exhausted)
        {
            throw new DomainRuleViolationException(
                ruleName: "PromotionAlreadyExhausted",
                message: $"Неможливо активувати промокод "{Code}", оскільки його ліміт використань уже вичерпано.",
                promotionId: Id);
        }

        Status = PromotionStatus.Active;
    }

    // Основне бізнес-правило Варіанта 4:
    // Промокод не можна використати до активації або після вичерпання ліміту
    public PromotionUsage Redeem(string customerName, Guid? screeningId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);

        if (Status == PromotionStatus.Draft)
        {
            throw new DomainRuleViolationException(
                ruleName: "PromotionNotActive",
                message: $"Промокод "{Code}" ще не активовано. Спочатку виконайте активацію.",
                promotionId: Id);
        }

        if (Status == PromotionStatus.Exhausted || _usages.Count >= MaxUsages)
        {
            throw new DomainRuleViolationException(
                ruleName: "PromotionLimitReached",
                message: $"Ліміт використань промокоду "{Code}" ({MaxUsages}) вичерпано.",
                promotionId: Id);
        }

        if (ScreeningId.HasValue && screeningId.HasValue && ScreeningId.Value != screeningId.Value)
        {
            throw new DomainRuleViolationException(
                ruleName: "PromotionScreeningMismatch",
                message: $"Промокод "{Code}" діє лише для сеансу {ScreeningId.Value}.",
                promotionId: Id);
        }

        var usage = new PromotionUsage(
            id: Guid.NewGuid(),
            promotionId: Id,
            customerName: customerName,
            screeningId: screeningId ?? ScreeningId,
            usedAt: DateTime.UtcNow);

        _usages.Add(usage);

        if (_usages.Count >= MaxUsages)
        {
            Status = PromotionStatus.Exhausted;
        }

        return usage;
    }
}
