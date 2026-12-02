using CinemaLab11.Domain.Models;

namespace CinemaLab11.Api.Contracts;

// Вхідні DTO (Request models) для POST-запитів
public sealed record CreateScreeningRequest(
    string MovieTitle,
    string HallName,
    int RowsCount,
    int SeatsPerRow,
    DateTime StartTime,
    decimal BasePrice);

public sealed record ReserveSeatRequest(
    string CustomerName,
    int Row,
    int Seat,
    string Tariff = "Regular");

// Вихідні DTO (Response models), щоб не повертати напряму domain entities
public sealed record ScreeningResponse(
    int Id,
    string MovieTitle,
    string HallName,
    int RowsCount,
    int SeatsPerRow,
    DateTime StartTime,
    decimal BasePrice,
    string Status,
    int TotalSeats,
    int SoldTickets,
    int AvailableSeats)
{
    public static ScreeningResponse FromDomain(Screening screening) =>
        new(
            Id: screening.Id,
            MovieTitle: screening.MovieTitle,
            HallName: screening.Hall.Name,
            RowsCount: screening.Hall.RowsCount,
            SeatsPerRow: screening.Hall.SeatsPerRow,
            StartTime: screening.StartTime,
            BasePrice: screening.BasePrice,
            Status: screening.Status.ToString(),
            TotalSeats: screening.TotalSeats,
            SoldTickets: screening.SoldTickets,
            AvailableSeats: screening.AvailableSeatsCount);
}

public sealed record ReservationResponse(
    int TicketId,
    int ScreeningId,
    string MovieTitle,
    string CustomerName,
    int Row,
    int Seat,
    string Tariff,
    decimal FinalPrice,
    int RemainingSeats,
    DateTime PurchaseTime)
{
    public static ReservationResponse FromDomain(Ticket ticket) =>
        new(
            TicketId: ticket.TicketId,
            ScreeningId: ticket.Screening.Id,
            MovieTitle: ticket.Screening.MovieTitle,
            CustomerName: ticket.CustomerName,
            Row: ticket.Row,
            Seat: ticket.Seat,
            Tariff: ticket.ModifierName,
            FinalPrice: ticket.FinalPrice,
            RemainingSeats: ticket.Screening.AvailableSeatsCount,
            PurchaseTime: ticket.PurchaseTime);
}
