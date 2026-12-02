using CinemaLab11.Domain.Models;

namespace CinemaLab11.Domain.Services;

// Сховище в оперативній пам'яті захищене від паралельних змін за допомогою Lock (.NET 10)
public class CinemaService
{
    private readonly Lock _syncRoot = new();
    private readonly List<Screening> _screenings = new();
    private readonly List<Ticket> _tickets = new();
    private readonly Action<string> _logger;
    private int _nextScreeningId = 1;
    private int _nextTicketId = 1;

    public event EventHandler<Ticket>? TicketPurchased;

    public CinemaService(Action<string>? logger = null)
    {
        _logger = logger ?? (_ => { });
    }

    public void AddScreening(Screening screening)
    {
        ArgumentNullException.ThrowIfNull(screening);

        lock (_syncRoot)
        {
            _screenings.Add(screening);
            if (screening.Id >= _nextScreeningId)
            {
                _nextScreeningId = screening.Id + 1;
            }
        }

        _logger($"Додано сеанс #{screening.Id}: "{screening.MovieTitle}" ({screening.Hall.Name}).");
    }

    public Screening CreateScreening(
        string movieTitle,
        string hallName,
        int rowsCount,
        int seatsPerRow,
        DateTime startTime,
        decimal basePrice)
    {
        lock (_syncRoot)
        {
            int id = _nextScreeningId++;
            var hall = new Hall(id, hallName, rowsCount, seatsPerRow);
            var screening = new Screening(id, movieTitle, hall, startTime, basePrice);
            _screenings.Add(screening);
            _logger($"Створено сеанс #{screening.Id}: "{screening.MovieTitle}" ({hall.Name}).");
            return screening;
        }
    }

    public Screening? GetScreeningById(int id)
    {
        lock (_syncRoot)
        {
            return _screenings.FirstOrDefault(s => s.Id == id);
        }
    }

    public IReadOnlyList<Screening> GetScreenings(ScreeningStatus? status = null)
    {
        lock (_syncRoot)
        {
            IEnumerable<Screening> query = _screenings;
            if (status.HasValue)
            {
                query = query.Where(s => s.Status == status.Value);
            }

            return query.ToList();
        }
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

        Ticket ticket;
        lock (_syncRoot)
        {
            screening.ReserveSeat(row, seat);
            ticket = new Ticket(_nextTicketId++, screening, customerName, row, seat, modifierName, finalPrice);
            _tickets.Add(ticket);
        }

        _logger($"Продано квиток #{ticket.TicketId} ({customerName}): ряд {row}, місце {seat}, сума {finalPrice} грн.");

        TicketPurchased?.Invoke(this, ticket);
        return ticket;
    }

    public IReadOnlyList<Screening> GetAllScreenings() => GetScreenings();

    public IReadOnlyList<Ticket> GetAllTickets()
    {
        lock (_syncRoot)
        {
            return _tickets.ToList();
        }
    }
}
