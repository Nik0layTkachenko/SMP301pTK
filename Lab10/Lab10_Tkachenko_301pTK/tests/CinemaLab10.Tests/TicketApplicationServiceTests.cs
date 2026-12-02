using CinemaLab10.Application;
using CinemaLab10.Exceptions;
using CinemaLab10.Infrastructure;
using CinemaLab10.Models;
using CinemaLab10.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace CinemaLab10.Tests;

// Додаткове завдання Лабораторної №10:
// підміна зовнішньої залежності IReceiptSender на InMemoryReceiptSender у тестовому проєкті
public class TicketApplicationServiceTests
{
    private static Screening CreateSampleScreening()
    {
        var hall = new Hall(1, "Зал IMAX", rowsCount: 4, seatsPerRow: 5); // 20 місць
        return new Screening(1, "Дюна: Частина друга", hall, new DateTime(2026, 12, 12, 19, 0, 0), 200m);
    }

    [Fact]
    public void BookSeat_WhenSeatIsFree_SendsReceiptToInMemorySender()
    {
        // Arrange
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        var screening = CreateSampleScreening();

        // Act
        Ticket ticket = appService.BookSeat(screening, "Олександр Коваль", row: 2, seat: 4, "Regular", PricingPolicies.Regular);

        // Assert
        Assert.Equal(19, screening.AvailableSeatsCount);
        var sent = Assert.Single(inMemoryReceiptSender.SentReceipts);
        Assert.Equal("Олександр Коваль", sent.Recipient);
        Assert.Contains($"Квиток #{ticket.TicketId}", sent.Message);
        Assert.Contains("ряд 2, місце 4", sent.Message);
    }

    [Fact]
    public void BookSeat_WhenSeatIsAlreadyOccupied_ThrowsAndDoesNotSendSecondReceipt()
    {
        // Arrange
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        var screening = CreateSampleScreening();
        appService.BookSeat(screening, "Олександр Коваль", row: 2, seat: 4, "Regular", PricingPolicies.Regular);
        int availableBeforeFailure = screening.AvailableSeatsCount;

        // Act & Assert
        Assert.Throws<DomainRuleViolationException>(() =>
            appService.BookSeat(screening, "Анна Шевченко", row: 2, seat: 4, "Weekend", PricingPolicies.Weekend));

        // Переконуємося, що стан не змінився і друге повідомлення НЕ було надіслано
        Assert.Equal(availableBeforeFailure, screening.AvailableSeatsCount);
        Assert.Single(inMemoryReceiptSender.SentReceipts);
        Assert.Equal("Олександр Коваль", inMemoryReceiptSender.SentReceipts[0].Recipient);
    }

    [Fact]
    public void BookSeat_WhenSeatNumberIsInvalid_ThrowsAndSendsNoReceipt()
    {
        // Arrange
        var cinemaService = new CinemaService();
        var inMemoryReceiptSender = new InMemoryReceiptSender();
        var appService = new TicketApplicationService(
            cinemaService,
            inMemoryReceiptSender,
            NullLogger<TicketApplicationService>.Instance);

        var screening = CreateSampleScreening();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            appService.BookSeat(screening, "Дмитро Ткач", row: 1, seat: -2, "Student", PricingPolicies.Student));

        Assert.Equal(20, screening.AvailableSeatsCount);
        Assert.Empty(inMemoryReceiptSender.SentReceipts);
    }
}
