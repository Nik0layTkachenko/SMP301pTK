using CinemaLab11.Domain.Models;

namespace CinemaLab11.Domain.Application;

public interface ITicketApplicationService
{
    Ticket BookSeat(
        Screening screening,
        string customerName,
        int row,
        int seat,
        string modifierName,
        Func<decimal, decimal> pricingModifier);

    Ticket BookSeatByScreeningId(
        int screeningId,
        string customerName,
        int row,
        int seat,
        string tariffName);
}
