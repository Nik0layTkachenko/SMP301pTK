using CinemaLab9.Exceptions;
using CinemaLab9.Models;
using CinemaLab9.Services;

namespace CinemaLab9.Tests;

public class ScreeningBookingTests
{
    // Допоміжна фабрика, щоб кожен тест працював із власними ізольованими даними
    private static Screening CreateSampleScreening(int rows = 5, int seatsPerRow = 10, decimal basePrice = 200m)
    {
        var hall = new Hall(1, "Зал IMAX", rows, seatsPerRow);
        return new Screening(1, "Дюна: Частина друга", hall, new DateTime(2026, 12, 10, 19, 0, 0), basePrice);
    }

    // Завдання 1 (Варіант 4): Перевірити успішне бронювання вільного місця
    [Fact]
    public void ReserveSeat_WhenSeatIsFree_MarksSeatAsOccupied()
    {
        // Arrange
        var screening = CreateSampleScreening();

        // Act
        screening.ReserveSeat(row: 2, seat: 4);

        // Assert
        Assert.True(screening.IsSeatOccupied(2, 4));
        Assert.Equal(1, screening.SoldTickets);
    }

    // Завдання 2 (Варіант 4): Перевірити відхилення нульового та від'ємного номера місця ([Theory])
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5)]
    public void PurchaseTicket_WhenSeatNumberIsZeroOrNegative_ThrowsArgumentOutOfRangeExceptionAndKeepsState(int invalidSeat)
    {
        // Arrange
        var screening = CreateSampleScreening();
        var service = new CinemaService();
        int initialAvailableSeats = screening.AvailableSeatsCount;

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.PurchaseTicket(screening, "Іван Петренко", row: 1, seat: invalidSeat, "Regular", PricingPolicies.Regular));

        Assert.Equal(initialAvailableSeats, screening.AvailableSeatsCount);
        Assert.Empty(service.GetAllTickets());
    }

    // Завдання 3 (Варіант 4): Перевірити правильне зменшення кількості вільних місць
    [Fact]
    public void PurchaseTicket_WhenValidSeatsAreBooked_DecreasesAvailableSeatsCount()
    {
        // Arrange
        var screening = CreateSampleScreening(rows: 3, seatsPerRow: 5); // 15 місць
        var service = new CinemaService();

        // Act
        var ticket1 = service.PurchaseTicket(screening, "Олександр Коваль", 1, 1, "Regular", PricingPolicies.Regular);
        var ticket2 = service.PurchaseTicket(screening, "Марія Бондар", 1, 2, "Student", PricingPolicies.Student);

        // Assert
        Assert.Equal(13, screening.AvailableSeatsCount);
        Assert.Equal(2, screening.SoldTickets);
        Assert.Equal(200m, ticket1.FinalPrice);
        Assert.Equal(160m, ticket2.FinalPrice);
    }

    // Завдання 4 (Варіант 4): Перевірити заборону повторного бронювання того самого місця
    [Fact]
    public void PurchaseTicket_WhenSeatAlreadyBooked_ThrowsDomainRuleViolationExceptionAndKeepsAvailableSeats()
    {
        // Arrange
        var screening = CreateSampleScreening(rows: 3, seatsPerRow: 5); // 15 місць
        var service = new CinemaService();
        service.PurchaseTicket(screening, "Олександр Коваль", row: 2, seat: 3, "Regular", PricingPolicies.Regular);
        int availableAfterFirstPurchase = screening.AvailableSeatsCount; // 14

        // Act & Assert
        var ex = Assert.Throws<DomainRuleViolationException>(() =>
            service.PurchaseTicket(screening, "Анна Шевченко", row: 2, seat: 3, "Weekend", PricingPolicies.Weekend));

        Assert.Equal("SeatAlreadyBooked", ex.RuleName);
        Assert.Equal(2, ex.Row);
        Assert.Equal(3, ex.Seat);
        Assert.Equal(availableAfterFirstPurchase, screening.AvailableSeatsCount);
        Assert.Single(service.GetAllTickets());
    }

    // Додаткова перевірка стану: заборона продажу квитка після початку сеансу
    [Fact]
    public void PurchaseTicket_WhenScreeningHasStarted_ThrowsInvalidOperationExceptionAndKeepsState()
    {
        // Arrange
        var screening = CreateSampleScreening();
        var service = new CinemaService();
        screening.StartScreening();
        int initialAvailable = screening.AvailableSeatsCount;

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            service.PurchaseTicket(screening, "Дмитро Ткач", row: 1, seat: 1, "Regular", PricingPolicies.Regular));

        Assert.Equal(ScreeningStatus.InProgress, screening.Status);
        Assert.Equal(initialAvailable, screening.AvailableSeatsCount);
        Assert.Empty(service.GetAllTickets());
    }
}
