namespace CinemaLab10.Abstractions;

// Абстракція зовнішньої залежності для відправлення квитанцій (DIP)
public interface IReceiptSender
{
    void SendReceipt(string recipient, string receiptMessage);
}
