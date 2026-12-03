using CinemaLab12.Api.Persistence;

namespace CinemaLab12.Api.Contracts;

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
    int Number,
    string Tariff = "Regular");

public sealed record TicketResponse(
    Guid Id,
    Guid ScreeningId,
    string CustomerName,
    int Row,
    int Number,
    string Tariff,
    decimal FinalPrice,
    DateTime PurchasedAt)
{
    public static TicketResponse FromRow(TicketRow row) =>
        new(
            Id: row.Id,
            ScreeningId: row.ScreeningRowId,
            CustomerName: row.CustomerName,
            Row: row.Row,
            Number: row.Number,
            Tariff: row.Tariff,
            FinalPrice: row.FinalPrice,
            PurchasedAt: row.PurchasedAt);
}

public sealed record ScreeningResponse(
    Guid Id,
    string MovieTitle,
    string HallName,
    int RowsCount,
    int SeatsPerRow,
    DateTime StartTime,
    decimal BasePrice,
    string Status,
    int TotalSeats,
    int TicketsSold,
    int AvailableSeats,
    IReadOnlyList<TicketResponse> Tickets)
{
    public static ScreeningResponse FromRow(ScreeningRow row)
    {
        int totalSeats = row.RowsCount * row.SeatsPerRow;
        int sold = row.Tickets.Count;
        var tickets = row.Tickets
            .OrderBy(t => t.Row)
            .ThenBy(t => t.Number)
            .Select(TicketResponse.FromRow)
            .ToList();

        return new ScreeningResponse(
            Id: row.Id,
            MovieTitle: row.MovieTitle,
            HallName: row.HallName,
            RowsCount: row.RowsCount,
            SeatsPerRow: row.SeatsPerRow,
            StartTime: row.StartTime,
            BasePrice: row.BasePrice,
            Status: row.Status,
            TotalSeats: totalSeats,
            TicketsSold: sold,
            AvailableSeats: totalSeats - sold,
            Tickets: tickets);
    }
}
