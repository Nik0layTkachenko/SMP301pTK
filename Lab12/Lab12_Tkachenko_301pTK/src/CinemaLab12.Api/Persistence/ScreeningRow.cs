namespace CinemaLab12.Api.Persistence;

// Клас збереження сеансу в SQLite (один ScreeningRow має багато TicketRow)
// Доменна сутність Screening залишається інкапсульованою
public sealed class ScreeningRow
{
    public Guid Id { get; set; }
    public string MovieTitle { get; set; } = "";
    public string HallName { get; set; } = "";
    public int RowsCount { get; set; }
    public int SeatsPerRow { get; set; }
    public DateTime StartTime { get; set; }
    public decimal BasePrice { get; set; }
    public string Status { get; set; } = "Scheduled";

    public List<TicketRow> Tickets { get; set; } = [];
}
