using Banking.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Domain.Services;

public interface IBankingService
{
    Task DepositAsync(Account account, decimal amount, string? reference = null, CancellationToken ct = default);
    Task WithdrawAsync(Account account, decimal amount, string? reference = null, CancellationToken ct = default);
    Task TransferAsync(Account from, Account to, decimal amount, string? reference = null, CancellationToken ct = default);
}
