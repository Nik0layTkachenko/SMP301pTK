namespace CinemaLab9.Services;

public class ConsoleNotificationSender : INotificationSender
{
    public void Send(string recipient, string message)
    {
        Console.WriteLine($"  [Notification -> {recipient}]: {message}");
    }
}
