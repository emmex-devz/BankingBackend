using Banking.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Statements.Queries;

public record GetMonthlyStatementQuery(Guid AccountId, int Year, int Month) : IRequest<IReadOnlyList<StatementLineDto>>;
public record StatementLineDto(DateTime Date, string Type, decimal Amount, string? Reference);

public class GetMonthlyStatementHandler : IRequestHandler<GetMonthlyStatementQuery, IReadOnlyList<StatementLineDto>>
{
    private readonly IAppDbContext _db;
    public GetMonthlyStatementHandler(IAppDbContext db) => _db = db;

    public Task<IReadOnlyList<StatementLineDto>> Handle(GetMonthlyStatementQuery request, CancellationToken ct)
    {
        var start = new DateTime(request.Year, request.Month, 1);
        var end = start.AddMonths(1);
        var list = _db.Transactions
            .Where(t => t.AccountId == request.AccountId && t.OccurredAt >= start && t.OccurredAt < end)
            .OrderBy(t => t.OccurredAt)
            .Select(t => new StatementLineDto(t.OccurredAt, t.Type.ToString(), t.Amount, t.Reference))
            .ToList();
        return Task.FromResult<IReadOnlyList<StatementLineDto>>(list);
    }
}
