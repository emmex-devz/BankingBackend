using Banking.Domain.Entities;
using Banking.Domain.Services;
using System;
using System.Threading.Tasks;
using Xunit;

public class BankingServiceTests
{
    [Fact]
    public async Task Deposit_Increases_Balance_And_Records_Transaction()
    {
        var svc = new BankingService();
        var acct = new Account { Balance = 0m };
        await svc.DepositAsync(acct, 100m, "ref");
        Assert.Equal(100m, acct.Balance);
        Assert.Single(acct.Transactions);
        Assert.Equal(TransactionType.Deposit, acct.Transactions[0].Type);
    }

    [Fact]
    public async Task Withdraw_Fails_When_Insufficient()
    {
        var svc = new BankingService();
        var acct = new Account { Balance = 10m };
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.WithdrawAsync(acct, 50m));
    }

    [Fact]
    public async Task Transfer_Moves_Funds_Between_Accounts()
    {
        var svc = new BankingService();
        var from = new Account { Balance = 100m };
        var to = new Account { Balance = 0m };
        await svc.TransferAsync(from, to, 40m);
        Assert.Equal(60m, from.Balance);
        Assert.Equal(40m, to.Balance);
    }
}
