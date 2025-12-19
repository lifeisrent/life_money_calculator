using System;

namespace calculator
{
    public enum TransactionType
    {
        Income,
        Withdrawal
    }

    public class Transaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; } = DateTime.Today;
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public TransactionType Type { get; set; } = TransactionType.Withdrawal;
    }
}
