using Banking.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Accounts.Queries;

public record GetAccountDetailsQuery(Guid AccountId) : IRequest<AccountDetailsDto>;

public record AccountDetailsDto(Guid Id, string AccountNumber, decimal Balance, string OwnerUserId, DateTime CreatedAt);

public class GetAccountDetailsHandler : IRequestHandler<GetAccountDetailsQuery, AccountDetailsDto>
{
    private readonly IAppDbContext _db;
    public GetAccountDetailsHandler(IAppDbContext db) => _db = db;

    public Task<AccountDetailsDto> Handle(GetAccountDetailsQuery request, CancellationToken ct)
    {
        var q = _db.Accounts.Where(a => a.Id == request.AccountId)
            .Select(a => new AccountDetailsDto(a.Id, a.AccountNumber, a.Balance, a.OwnerUserId, a.CreatedAt))
            .FirstOrDefault();
        if (q is null) throw new KeyNotFoundException("Account not found");
        return Task.FromResult(q);
    }

   
}
