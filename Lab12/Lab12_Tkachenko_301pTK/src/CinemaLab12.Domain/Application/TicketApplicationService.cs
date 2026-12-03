using CinemaLab12.Domain.Abstractions;
using CinemaLab12.Domain.Exceptions;
using CinemaLab12.Domain.Models;
using CinemaLab12.Domain.Services;
using Microsoft.Extensions.Logging;

namespace CinemaLab12.Domain.Application;

public sealed class TicketApplicationService(
    CinemaService cinemaService,
    IReceiptSender receiptSender,
    ILogger<TicketApplicationService> logger) : ITicketApplicationService
{
    public Ticket BookSeat(
        Screening screening,
        string customerName,
        int row,
        int seat,
        string modifierName,
        Func<decimal, decimal> pricingModifier)
    {
        ArgumentNullException.ThrowIfNull(screening);

        logger.LogInformation(
            "Початок бронювання місця (ряд {Row}, місце {Seat}) для {CustomerName} на сеанс #{ScreeningId} ({MovieTitle})",
            row,
            seat,
            customerName,
            screening.Id,
            screening.MovieTitle);

        try
        {
            Ticket ticket = cinemaService.PurchaseTicket(
                screening,
                customerName,
                row,
                seat,
                modifierName,
                pricingModifier);

            string receiptMessage =
                $"Квиток #{ticket.TicketId} на фільм "{screening.MovieTitle}" ({screening.Hall.Name}), " +
                $"ряд {ticket.Row}, місце {ticket.Seat}, тариф '{ticket.ModifierName}', до сплати: {ticket.FinalPrice} грн.";

            receiptSender.SendReceipt(customerName, receiptMessage);

            logger.LogInformation(
                "Успішно оформлено квиток #{TicketId} для {CustomerName} (ряд {Row}, місце {Seat}, сума {FinalPrice} грн)",
                ticket.TicketId,
                customerName,
                ticket.Row,
                ticket.Seat,
                ticket.FinalPrice);

            return ticket;
        }
        catch (DomainRuleViolationException ex)
        {
            logger.LogWarning(
                "Конфлікт бронювання для {CustomerName}: місце (ряд {Row}, місце {Seat}) уже зайняте. Правило: {RuleName}",
                customerName,
                row,
                seat,
                ex.RuleName);

            throw;
        }
    }
}
