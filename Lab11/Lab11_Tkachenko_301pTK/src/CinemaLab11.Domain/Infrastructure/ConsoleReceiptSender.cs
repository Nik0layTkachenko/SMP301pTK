using CinemaLab11.Domain.Abstractions;

namespace CinemaLab11.Domain.Infrastructure;

public sealed class ConsoleReceiptSender : IReceiptSender
{
    public void SendReceipt(string recipient, string receiptMessage)
    {
        Console.WriteLine($"  [ConsoleReceiptSender -> {recipient}]: {receiptMessage}");
    }
}
