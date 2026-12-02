using CinemaLab9.Services;

namespace CinemaLab9.Tests.Fakes;

// Проста fake-реалізація інтерфейсу INotificationSender для перевірки сповіщень у тестах
public class FakeNotificationSender : INotificationSender
{
    public List<(string Recipient, string Message)> SentNotifications { get; } = new();

    public void Send(string recipient, string message)
    {
        SentNotifications.Add((recipient, message));
    }
}
