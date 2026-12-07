using System;

namespace Banking.Domain.Entities;

public enum TransactionType { Deposit, Withdrawal, TransferOut, TransferIn }

public class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Reference { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string? Metadata { get; set; }

    public Account? Account { get; set; }
}
