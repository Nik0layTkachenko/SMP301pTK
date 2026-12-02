using CinemaLab11.Domain.Services;

namespace CinemaLab11.Tests.Fakes;

public class FakeNotificationSender : INotificationSender
{
    public List<(string Recipient, string Message)> SentNotifications { get; } = new();

    public void Send(string recipient, string message)
    {
        SentNotifications.Add((recipient, message));
    }
}
