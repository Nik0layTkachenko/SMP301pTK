namespace CinemaLab10.Services;

public interface INotificationSender
{
    void Send(string recipient, string message);
}
