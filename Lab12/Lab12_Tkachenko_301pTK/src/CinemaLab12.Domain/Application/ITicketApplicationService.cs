using CinemaLab12.Domain.Models;

namespace CinemaLab12.Domain.Application;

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
