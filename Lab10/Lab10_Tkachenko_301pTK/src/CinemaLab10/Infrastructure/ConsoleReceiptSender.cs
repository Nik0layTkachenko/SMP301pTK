using CinemaLab10.Abstractions;

namespace CinemaLab10.Infrastructure;

// Реалізація 1: виведення повідомлення про квиток у консоль (SRP)
public sealed class ConsoleReceiptSender : IReceiptSender
{
    public void SendReceipt(string recipient, string receiptMessage)
    {
        Console.WriteLine($"  [ConsoleReceiptSender -> {recipient}]: {receiptMessage}");
    }
}
