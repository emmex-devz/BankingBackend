using Banking.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Domain.Services;

public class BankingService : IBankingService
{
    public Task DepositAsync(Account account, decimal amount, string? reference = null, CancellationToken ct = default)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive.");
        account.Balance += amount;
        account.Transactions.Add(new Transaction {
            AccountId = account.Id,
            Amount = amount,
            Type = TransactionType.Deposit,
            Reference = reference
        });
        return Task.CompletedTask;
    }

    public Task WithdrawAsync(Account account, decimal amount, string? reference = null, CancellationToken ct = default)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive.");
        if (account.Balance < amount) throw new InvalidOperationException("Insufficient funds.");
        account.Balance -= amount;
        account.Transactions.Add(new Transaction {
            AccountId = account.Id,
            Amount = amount,
            Type = TransactionType.Withdrawal,
            Reference = reference
        });
        return Task.CompletedTask;
    }

    public Task TransferAsync(Account from, Account to, decimal amount, string? reference = null, CancellationToken ct = default)
    {
        if (from.Id == to.Id) throw new ArgumentException("Cannot transfer to same account.");
        if (amount <= 0) throw new ArgumentException("Amount must be positive.");
        if (from.Balance < amount) throw new InvalidOperationException("Insufficient funds.");

        from.Balance -= amount;
        to.Balance += amount;

        from.Transactions.Add(new Transaction {
            AccountId = from.Id,
            Amount = amount,
            Type = TransactionType.TransferOut,
            Reference = reference
        });
        to.Transactions.Add(new Transaction {
            AccountId = to.Id,
            Amount = amount,
            Type = TransactionType.TransferIn,
            Reference = reference
        });
        return Task.CompletedTask;
    }
}
