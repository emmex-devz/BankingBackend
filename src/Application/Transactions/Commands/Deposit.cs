using Banking.Application.Common;
using Banking.Domain.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Transactions.Commands;

public record DepositCommand(Guid AccountId, decimal Amount, string? Reference) : IRequest;

public class DepositHandler : IRequestHandler<DepositCommand>
{
    private readonly IAppDbContext _db;
    private readonly IBankingService _svc;
    public DepositHandler(IAppDbContext db, IBankingService svc) { _db = db; _svc = svc; }

    public async Task<Unit> Handle(DepositCommand request, CancellationToken ct)
    {
        var account = await _db.FindAccountAsync(request.AccountId, ct) 
                     ?? throw new KeyNotFoundException("Account not found");
        await _svc.DepositAsync(account, request.Amount, request.Reference, ct);
        foreach (var t in account.Transactions) await _db.AddTransactionAsync(t, ct);
        await _db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
