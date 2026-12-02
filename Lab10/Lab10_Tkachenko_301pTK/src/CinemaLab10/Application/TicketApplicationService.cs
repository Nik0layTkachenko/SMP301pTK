using CinemaLab10.Abstractions;
using CinemaLab10.Exceptions;
using CinemaLab10.Models;
using CinemaLab10.Services;
using Microsoft.Extensions.Logging;

namespace CinemaLab10.Application;

// Прикладний сервіс (SRP + DIP): координує бронювання місця, надсилання квитанції та журналювання.
// Усі предметні інваріанти залишаються у доменному класі Screening.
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

        // Інформаційне повідомлення 1 (із використанням шаблону повідомлення, без інтерполяції)
        logger.LogInformation(
            "Початок бронювання місця (ряд {Row}, місце {Seat}) для {CustomerName} на сеанс #{ScreeningId} ({MovieTitle})",
            row,
            seat,
            customerName,
            screening.Id,
            screening.MovieTitle);

        try
        {
            // Делегуємо доменну операцію (перевірка залу, статусу та зайнятості виконується у Screening)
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

            // Відправлення квитанції через абстракцію IReceiptSender лише після успішного бронювання
            receiptSender.SendReceipt(customerName, receiptMessage);

            // Інформаційне повідомлення 2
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
            // Попередження при спробі бронювання вже зайнятого місця зі збереженням винятку та стану
            logger.LogWarning(
                "Відмова у бронюванні для {CustomerName}: місце (ряд {Row}, місце {Seat}) на сеанс #{ScreeningId} вже зайняте. Вільних місць без змін: {AvailableSeats}. Правило: {RuleName}",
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
