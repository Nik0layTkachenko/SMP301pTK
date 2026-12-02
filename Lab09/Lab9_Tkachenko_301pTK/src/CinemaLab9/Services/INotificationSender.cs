namespace CinemaLab9.Services;

// Інтерфейс для відправлення сповіщень (дає змогу підставити fake-реалізацію у тестах)
public interface INotificationSender
{
    void Send(string recipient, string message);
}
