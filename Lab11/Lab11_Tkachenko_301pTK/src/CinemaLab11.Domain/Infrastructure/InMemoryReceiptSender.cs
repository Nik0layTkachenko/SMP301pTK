using CinemaLab11.Domain.Abstractions;

namespace CinemaLab11.Domain.Infrastructure;

public sealed record SentReceipt(string Recipient, string Message, DateTime SentAt);

public sealed class InMemoryReceiptSender : IReceiptSender
{
    private readonly Lock _syncRoot = new();
    private readonly List<SentReceipt> _sentReceipts = new();

    public IReadOnlyList<SentReceipt> SentReceipts
    {
        get
        {
            lock (_syncRoot)
            {
                return _sentReceipts.ToList();
            }
        }
    }

    public void SendReceipt(string recipient, string receiptMessage)
    {
        lock (_syncRoot)
        {
            _sentReceipts.Add(new SentReceipt(recipient, receiptMessage, DateTime.Now));
        }
    }
}
