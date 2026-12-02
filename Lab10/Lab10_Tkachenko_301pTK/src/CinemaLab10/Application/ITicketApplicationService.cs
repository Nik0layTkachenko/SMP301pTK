using CinemaLab10.Models;

namespace CinemaLab10.Application;

public interface ITicketApplicationService
{
    Ticket BookSeat(
        Screening screening,
        string customerName,
        int row,
        int seat,
        string modifierName,
        Func<decimal, decimal> pricingModifier);
}
