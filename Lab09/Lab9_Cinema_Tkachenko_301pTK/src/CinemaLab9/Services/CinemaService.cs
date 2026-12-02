using CinemaLab9.Models;

namespace CinemaLab9.Services;

public class CinemaService
{
    private readonly List<Screening> _screenings = new();
    private readonly List<Ticket> _tickets = new();
    private readonly Action<string> _logger;
    private int _nextTicketId = 1;

    public event EventHandler<Ticket>? TicketPurchased;

    public CinemaService(Action<string>? logger = null)
    {
        _logger = logger ?? (_ => { });
    }

    public void AddScreening(Screening screening)
    {
        ArgumentNullException.ThrowIfNull(screening);
        _screenings.Add(screening);
        _logger($"Додано сеанс #{screening.Id}: "{screening.MovieTitle}" ({screening.Hall.Name}).");
    }

    public Ticket PurchaseTicket(
        Screening screening,
        string customerName,
        int row,
        int seat,
        string modifierName,
        Func<decimal, decimal> pricingModifier)
    {
        ArgumentNullException.ThrowIfNull(screening);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(modifierName);
        ArgumentNullException.ThrowIfNull(pricingModifier);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(row);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seat);

        decimal finalPrice = pricingModifier(screening.BasePrice);
        if (finalPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(finalPrice),
                "Ціна квитка повинна бути більшою за нуль.");
        }

        // Спочатку перевіряємо та бронюємо місце; за помилки стан не змінюється
        screening.ReserveSeat(row, seat);

        var ticket = new Ticket(_nextTicketId++, screening, customerName, row, seat, modifierName, finalPrice);
        _tickets.Add(ticket);

        _logger($"Продано квиток #{ticket.TicketId} ({customerName}): ряд {row}, місце {seat}, сума {finalPrice} грн.");

        // Подія викликається лише після успішного завершення операції
        TicketPurchased?.Invoke(this, ticket);
        return ticket;
    }

    public IReadOnlyList<Screening> GetAllScreenings() => _screenings;
    public IReadOnlyList<Ticket> GetAllTickets() => _tickets;
}
