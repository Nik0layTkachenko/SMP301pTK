using CinemaLab10.Abstractions;

namespace CinemaLab10.Infrastructure;

public sealed record SentReceipt(string Recipient, string Message, DateTime SentAt);

// Реалізація 2: збереження повідомлень у внутрішній колекції в пам'яті (для тестів та демонстрації OCP/DIP)
public sealed class InMemoryReceiptSender : IReceiptSender
{
    private readonly List<SentReceipt> _sentReceipts = new();

    public IReadOnlyList<SentReceipt> SentReceipts => _sentReceipts;

    public void SendReceipt(string recipient, string receiptMessage)
    {
        _sentReceipts.Add(new SentReceipt(recipient, receiptMessage, DateTime.Now));
    }
}
