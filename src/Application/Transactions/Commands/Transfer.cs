using Banking.Application.Common;
using Banking.Domain.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Transactions.Commands;

public record TransferCommand(Guid FromAccountId, Guid ToAccountId, decimal Amount, string? Reference) : IRequest;

public class TransferHandler : IRequestHandler<TransferCommand>
{
    private readonly IAppDbContext _db;
    private readonly IBankingService _svc;
    public TransferHandler(IAppDbContext db, IBankingService svc) { _db = db; _svc = svc; }

    public async Task<Unit> Handle(TransferCommand request, CancellationToken ct)
    {
        var from = await _db.FindAccountAsync(request.FromAccountId, ct) 
                  ?? throw new KeyNotFoundException("From account not found");
        var to = await _db.FindAccountAsync(request.ToAccountId, ct) 
                ?? throw new KeyNotFoundException("To account not found");

        await _svc.TransferAsync(from, to, request.Amount, request.Reference, ct);
        foreach (var t in from.Transactions.Concat(to.Transactions)) await _db.AddTransactionAsync(t, ct);
        await _db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
