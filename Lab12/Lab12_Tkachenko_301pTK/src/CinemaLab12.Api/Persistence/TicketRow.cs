namespace CinemaLab12.Api.Persistence;

// Клас збереження квитка в SQLite зі зовнішнім ключем ScreeningRowId (FK)
public sealed class TicketRow
{
    public Guid Id { get; set; }
    public Guid ScreeningRowId { get; set; }
    public ScreeningRow? Screening { get; set; }

    public string CustomerName { get; set; } = "";
    public int Row { get; set; }
    public int Number { get; set; }
    public string Tariff { get; set; } = "Regular";
    public decimal FinalPrice { get; set; }
    public DateTime PurchasedAt { get; set; }
}
