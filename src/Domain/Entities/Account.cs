using System;
using System.Collections.Generic;

namespace Banking.Domain.Entities;

public class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string AccountNumber { get; set; } = default!;
    public string OwnerUserId { get; set; } = default!;
    public decimal Balance { get; set; } // derived via transactions but kept for performance (guarded by concurrency)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public List<Transaction> Transactions { get; set; } = new();
}
