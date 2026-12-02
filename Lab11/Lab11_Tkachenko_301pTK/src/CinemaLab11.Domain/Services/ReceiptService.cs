using CinemaLab11.Domain.Models;

namespace CinemaLab11.Domain.Services;

public class ReceiptService
{
    private readonly INotificationSender? _notificationSender;

    public int IssuedReceiptsCount { get; private set; }

    public ReceiptService(INotificationSender? notificationSender = null)
    {
        _notificationSender = notificationSender;
    }

    public void Handle(object? sender, Ticket ticket)
    {
        IssuedReceiptsCount++;
        string text = $"Чек #{ticket.TicketId}: "{ticket.Screening.MovieTitle}", ряд {ticket.Row}, місце {ticket.Seat}, до сплати {ticket.FinalPrice} грн.";
        _notificationSender?.Send(ticket.CustomerName, text);
    }
}
