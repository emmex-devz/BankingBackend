using Banking.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Transactions.Queries;

public record GetTransactionsQuery(Guid AccountId, int Page = 1, int PageSize = 50) : IRequest<IReadOnlyList<TransactionDto>>;
public record TransactionDto(Guid Id, decimal Amount, string Type, string? Reference, DateTime OccurredAt);

public class GetTransactionsHandler : IRequestHandler<GetTransactionsQuery, IReadOnlyList<TransactionDto>>
{
    private readonly IAppDbContext _db;
    public GetTransactionsHandler(IAppDbContext db) => _db = db;

    public Task<IReadOnlyList<TransactionDto>> Handle(GetTransactionsQuery request, CancellationToken ct)
    {
        var list = _db.Transactions
            .Where(t => t.AccountId == request.AccountId)
            .OrderByDescending(t => t.OccurredAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(t => new TransactionDto(t.Id, t.Amount, t.Type.ToString(), t.Reference, t.OccurredAt))
            .ToList();
        return Task.FromResult<IReadOnlyList<TransactionDto>>(list);
    }
}
