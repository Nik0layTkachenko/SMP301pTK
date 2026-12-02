namespace CinemaLab11.Domain.Services;

public static class PricingPolicies
{
    public static readonly Func<decimal, decimal> Regular =
        price => price;

    public static readonly Func<decimal, decimal> Student =
        price => Math.Round(price * 0.80m, 2);

    public static readonly Func<decimal, decimal> Weekend =
        price => Math.Round(price * 1.20m, 2);

    public static Func<decimal, decimal> Resolve(string? tariffName)
    {
        return tariffName?.Trim().ToLowerInvariant() switch
        {
            null or "" or "regular" => Regular,
            "student" => Student,
            "weekend" => Weekend,
            _ => throw new ArgumentException(
                $"Невідомий тариф "{tariffName}". Доступні тарифи: Regular, Student, Weekend.",
                nameof(tariffName))
        };
    }
}
