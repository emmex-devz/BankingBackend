using Banking.Domain.Entities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Common;

public interface IAppDbContext
{
    IQueryable<Account> Accounts { get; }
    IQueryable<Transaction> Transactions { get; }
    Task<Account?> FindAccountAsync(Guid id, CancellationToken ct = default);
    Task AddAccountAsync(Account account, CancellationToken ct = default);
    Task AddTransactionAsync(Transaction txn, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
   
}
