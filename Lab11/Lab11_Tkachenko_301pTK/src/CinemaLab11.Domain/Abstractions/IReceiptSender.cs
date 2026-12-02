namespace CinemaLab11.Domain.Abstractions;

public interface IReceiptSender
{
    void SendReceipt(string recipient, string receiptMessage);
}
