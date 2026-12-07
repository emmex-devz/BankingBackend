
using Banking.Application.Common;
using Banking.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Security.Cryptography;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Threading;
using Microsoft.Extensions.Configuration;

namespace Banking.Infrastructure.Persistence;

public class ApplicationUser : IdentityUser
{
    public string? EncryptedTaxId { get; set; }
}

public class AppDbContext : IdentityDbContext<ApplicationUser>, IAppDbContext
{
    private readonly IEncryptionService _encryption;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IEncryptionService encryption) : base(options)
    {
        _encryption = encryption;
    }

    public DbSet<Account> AccountsDb => Set<Account>();
    public DbSet<Transaction> TransactionsDb => Set<Transaction>();

    IQueryable<Account> IAppDbContext.Accounts => AccountsDb.AsQueryable();
    IQueryable<Transaction> IAppDbContext.Transactions => TransactionsDb.AsQueryable();

    public Task<Account?> FindAccountAsync(Guid id, CancellationToken ct = default)
        => AccountsDb.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task AddAccountAsync(Account account, CancellationToken ct = default)
        => await AccountsDb.AddAsync(account, ct);

    public async Task AddTransactionAsync(Transaction txn, CancellationToken ct = default)
        => await TransactionsDb.AddAsync(txn, ct);

    public new async Task SaveChangesAsync(CancellationToken ct = default)
        => await base.SaveChangesAsync(ct);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Account>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.AccountNumber).IsUnique();
            e.Property(x => x.Balance).HasColumnType("decimal(18,2)");
            e.HasMany(x => x.Transactions)
                .WithOne(t => t.Account!)
                .HasForeignKey(t => t.AccountId);
        });

        builder.Entity<Transaction>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.HasIndex(x => new { x.AccountId, x.OccurredAt });
        });

        var converter = new ValueConverter<string?, string?>(
            v => v == null ? null : _encryption.Encrypt(v),
            v => v == null ? null : _encryption.Decrypt(v)
        );

        builder.Entity<ApplicationUser>()
            .Property(u => u.EncryptedTaxId)
            .HasConversion(converter);
    }
}

public interface IEncryptionService
{
    string Encrypt(string plain);
    string Decrypt(string cipher);
}

public class AesEncryptionService : IEncryptionService
{
    private readonly byte[] _key;

    public AesEncryptionService(IConfiguration config)
    {
        var b64 = config["Encryption:Key"]
            ?? throw new InvalidOperationException("Encryption:Key missing");

        _key = Convert.FromBase64String(b64);

        if (_key.Length != 32)
            throw new InvalidOperationException("Encryption key must be 32 bytes (base64).");
    }

    public string Encrypt(string plain)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        using var enc = aes.CreateEncryptor();

        var bytes = Encoding.UTF8.GetBytes(plain);
        var cipher = enc.TransformFinalBlock(bytes, 0, bytes.Length);

        return Convert.ToBase64String(aes.IV.Concat(cipher).ToArray());
    }

    public string Decrypt(string cipherText)
    {
        var all = Convert.FromBase64String(cipherText);
        var iv = all.Take(16).ToArray();
        var cipher = all.Skip(16).ToArray();

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = iv;

        using var dec = aes.CreateDecryptor();

        var bytes = dec.TransformFinalBlock(cipher, 0, cipher.Length);
        return Encoding.UTF8.GetString(bytes);
    }
}
