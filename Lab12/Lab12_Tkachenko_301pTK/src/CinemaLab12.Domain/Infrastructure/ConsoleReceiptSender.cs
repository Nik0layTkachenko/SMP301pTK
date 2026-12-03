using CinemaLab12.Domain.Abstractions;

namespace CinemaLab12.Domain.Infrastructure;

public sealed class ConsoleReceiptSender : IReceiptSender
{
    public void SendReceipt(string recipient, string receiptMessage)
    {
        Console.WriteLine($"  [ConsoleReceiptSender -> {recipient}]: {receiptMessage}");
    }
}
