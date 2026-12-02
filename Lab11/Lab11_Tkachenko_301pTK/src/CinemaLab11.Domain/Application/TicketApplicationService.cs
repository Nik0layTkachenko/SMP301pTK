using CinemaLab11.Domain.Abstractions;
using CinemaLab11.Domain.Exceptions;
using CinemaLab11.Domain.Models;
using CinemaLab11.Domain.Services;
using Microsoft.Extensions.Logging;

namespace CinemaLab11.Domain.Application;

public sealed class TicketApplicationService(
    CinemaService cinemaService,
    IReceiptSender receiptSender,
    ILogger<TicketApplicationService> logger) : ITicketApplicationService
{
    public Ticket BookSeatByScreeningId(
        int screeningId,
        string customerName,
        int row,
        int seat,
        string tariffName)
    {
        Screening screening = cinemaService.GetScreeningById(screeningId)
            ?? throw new KeyNotFoundException($"Сеанс із ідентифікатором #{screeningId} не знайдено.");

        string normalizedTariff = string.IsNullOrWhiteSpace(tariffName) ? "Regular" : tariffName.Trim();
        Func<decimal, decimal> pricingModifier = PricingPolicies.Resolve(normalizedTariff);

        return BookSeat(screening, customerName, row, seat, normalizedTariff, pricingModifier);
    }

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
                "Успішно оформлено квиток #{TicketId} для {CustomerName} (ряд {Row}, місце {Seat}, сума {FinalPrice} грн). Вільних місць залишилось: {AvailableSeats}",
                ticket.TicketId,
                customerName,
                ticket.Row,
                ticket.Seat,
                ticket.FinalPrice,
                screening.AvailableSeatsCount);

            return ticket;
        }
        catch (DomainRuleViolationException ex)
        {
            logger.LogWarning(
                "Конфлікт бронювання для {CustomerName}: місце (ряд {Row}, місце {Seat}) на сеанс #{ScreeningId} вже зайняте. Вільних місць: {AvailableSeats}. Правило: {RuleName}",
                customerName,
                row,
                seat,
                screening.Id,
                screening.AvailableSeatsCount,
                ex.RuleName);

            throw;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            logger.LogError(
                ex,
                "Помилка бронювання місця (ряд {Row}, місце {Seat}) на сеанс #{ScreeningId} для {CustomerName}",
                row,
                seat,
                screening.Id,
                customerName);

            throw;
        }
    }
}
