namespace CinemaLab11.Domain.Services;

public interface INotificationSender
{
    void Send(string recipient, string message);
}
