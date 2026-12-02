using CinemaLab9.Models;

namespace CinemaLab9.Services;

// Другий підписник (Subscriber 2) — оновлює статистику продажів
public class StatisticsService
{
    public int TicketsSoldCount { get; private set; }
    public decimal TotalRevenue { get; private set; }

    public void Handle(object? sender, Ticket ticket)
    {
        TicketsSoldCount++;
        TotalRevenue += ticket.FinalPrice;
    }
}
