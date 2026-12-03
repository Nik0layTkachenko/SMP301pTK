namespace CinemaLab12.Domain.Abstractions;

public interface IReceiptSender
{
    void SendReceipt(string recipient, string receiptMessage);
}
