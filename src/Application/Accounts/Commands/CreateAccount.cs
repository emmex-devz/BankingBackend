using Banking.Application.Common;
using Banking.Domain.Entities;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Banking.Application.Accounts.Commands;

public record CreateAccountCommand(string OwnerUserId) : IRequest<Guid>;

public class CreateAccountHandler : IRequestHandler<CreateAccountCommand, Guid>
{
    private readonly IAppDbContext _db;
    public CreateAccountHandler(IAppDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateAccountCommand request, CancellationToken ct)
    {
        var account = new Account {
            OwnerUserId = request.OwnerUserId,
            AccountNumber = $"AC-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Random.Shared.Next(1000,9999)}",
            Balance = 0m
        };
        await _db.AddAccountAsync(account, ct);
        await _db.SaveChangesAsync(ct);
        return account.Id;
    }
}
