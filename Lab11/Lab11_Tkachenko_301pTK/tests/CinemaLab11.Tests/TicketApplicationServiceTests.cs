using CinemaLab11.Domain.Application;
using CinemaLab11.Domain.Exceptions;
using CinemaLab11.Domain.Infrastructure;
using CinemaLab11.Domain.Models;
using CinemaLab11.Domain.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace CinemaLab11.Tests;

public class TicketApplicationServiceTests
{
    private static Screening CreateSampleScreening()
    {
        var hall = new Hall(1, "Зал IMAX", rowsCount: 4, seatsPerRow: 5);
        return new Screening(1, "Дюна: Частина друга", hall, new DateTime(2026, 12, 12, 19, 0, 0), 200m);
    }

    [Fact]
    public void BookSeat_WhenSeatIsFree_SendsReceiptToInMemorySender()
    {
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        var screening = CreateSampleScreening();

        Ticket ticket = appService.BookSeat(screening, "Олександр Коваль", row: 2, seat: 4, "Regular", PricingPolicies.Regular);

        Assert.Equal(19, screening.AvailableSeatsCount);
        var sent = Assert.Single(inMemoryReceiptSender.SentReceipts);
        Assert.Equal("Олександр Коваль", sent.Recipient);
        Assert.Contains($"Квиток #{ticket.TicketId}", sent.Message);
        Assert.Contains("ряд 2, місце 4", sent.Message);
    }

    [Fact]
    public void BookSeat_WhenSeatIsAlreadyOccupied_ThrowsAndDoesNotSendSecondReceipt()
    {
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        var screening = CreateSampleScreening();
        appService.BookSeat(screening, "Олександр Коваль", row: 2, seat: 4, "Regular", PricingPolicies.Regular);
        int availableBeforeFailure = screening.AvailableSeatsCount;

        Assert.Throws<DomainRuleViolationException>(() =>
            appService.BookSeat(screening, "Анна Шевченко", row: 2, seat: 4, "Weekend", PricingPolicies.Weekend));

        Assert.Equal(availableBeforeFailure, screening.AvailableSeatsCount);
        Assert.Single(inMemoryReceiptSender.SentReceipts);
    }

    [Fact]
    public void BookSeatByScreeningId_WhenScreeningDoesNotExist_ThrowsKeyNotFoundException()
    {
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        Assert.Throws<KeyNotFoundException>(() =>
            appService.BookSeatByScreeningId(999, "Марія Бондар", row: 1, seat: 1, "Regular"));

        Assert.Empty(inMemoryReceiptSender.SentReceipts);
    }
}
