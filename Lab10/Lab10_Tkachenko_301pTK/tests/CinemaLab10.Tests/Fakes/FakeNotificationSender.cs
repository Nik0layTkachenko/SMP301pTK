using CinemaLab10.Services;

namespace CinemaLab10.Tests.Fakes;

public class FakeNotificationSender : INotificationSender
{
    public List<(string Recipient, string Message)> SentNotifications { get; } = new();

    public void Send(string recipient, string message)
    {
        SentNotifications.Add((recipient, message));
    }
}
