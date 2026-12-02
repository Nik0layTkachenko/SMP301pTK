using CinemaLab9.Models;
using CinemaLab9.Services;
using CinemaLab9.Tests.Fakes;

namespace CinemaLab9.Tests;

public class CinemaEventsAndNotificationsTests
{
    private static Screening CreateSampleScreening()
    {
        var hall = new Hall(1, "Зал 2", rowsCount: 4, seatsPerRow: 6);
        return new Screening(1, "Інтерстеллар", hall, new DateTime(2026, 12, 11, 20, 30, 0), 180m);
    }

    // Завдання 5 (Варіант 4): Перевірити, що TicketPurchased не виникає після невдалого продажу
    [Fact]
    public void PurchaseTicket_WhenPurchaseFails_DoesNotRaiseTicketPurchasedEvent()
    {
        // Arrange
        var screening = CreateSampleScreening();
        var service = new CinemaService();
        int eventCount = 0;
        service.TicketPurchased += (_, _) => eventCount++;

        // Act & Assert: намагаємося купити місце, якого немає у залі (ряд 9, місце 9)
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.PurchaseTicket(screening, "Ігор Мельник", row: 9, seat: 9, "Regular", PricingPolicies.Regular));

        Assert.Equal(0, eventCount);
        Assert.Equal(screening.TotalSeats, screening.AvailableSeatsCount);
    }

    // Перевірка, що подія TicketPurchased виникає рівно один раз після успішного продажу
    [Fact]
    public void PurchaseTicket_WhenPurchaseSucceeds_RaisesTicketPurchasedEventOnce()
    {
        // Arrange
        var screening = CreateSampleScreening();
        var service = new CinemaService();
        int eventCount = 0;
        Ticket? receivedTicket = null;

        service.TicketPurchased += (_, ticket) =>
        {
            eventCount++;
            receivedTicket = ticket;
        };

        // Act
        var purchasedTicket = service.PurchaseTicket(screening, "Марія Бондар", row: 2, seat: 5, "Student", PricingPolicies.Student);

        // Assert
        Assert.Equal(1, eventCount);
        Assert.NotNull(receivedTicket);
        Assert.Equal(purchasedTicket.TicketId, receivedTicket.TicketId);
        Assert.Equal(144m, receivedTicket.FinalPrice);
    }

    // Додаткове завдання: перевірка fake-сервісу сповіщень та виклику двох підписників на одну подію
    [Fact]
    public void PurchaseTicket_WithTwoSubscribersAndFakeSender_NotifiesBothSubscribersAndRecordsMessage()
    {
        // Arrange
        var screening = CreateSampleScreening();
        var service = new CinemaService();
        var fakeNotificationSender = new FakeNotificationSender();
        var receiptService = new ReceiptService(fakeNotificationSender);
        var statisticsService = new StatisticsService();

        service.TicketPurchased += receiptService.Handle;
        service.TicketPurchased += statisticsService.Handle;

        // Act
        service.PurchaseTicket(screening, "Олена Кравченко", row: 3, seat: 2, "Weekend", PricingPolicies.Weekend);

        // Assert
        Assert.Equal(1, receiptService.IssuedReceiptsCount);
        Assert.Equal(1, statisticsService.TicketsSoldCount);
        Assert.Equal(216m, statisticsService.TotalRevenue);

        var notification = Assert.Single(fakeNotificationSender.SentNotifications);
        Assert.Equal("Олена Кравченко", notification.Recipient);
        Assert.Contains("Інтерстеллар", notification.Message);
        Assert.Contains("ряд 3, місце 2", notification.Message);
    }
}
