
using Api.Models;
using Banking.Application.Accounts.Commands;
using Banking.Application.Accounts.Queries;
using Banking.Application.Common;
using Banking.Application.Statements.Queries;
using Banking.Application.Transactions.Commands;
using Banking.Application.Transactions.Queries;
using Banking.Domain.Services;
using Banking.Infrastructure.Payments;
using Banking.Infrastructure.Persistence;
using Banking.Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// SQL Server Database
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Database connection string 'Default' is missing.");

    options.UseSqlServer(connectionString);
});

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// JWT
var key = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key missing");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<JwtTokenService>();

// MediatR + Domain services
builder.Services.AddMediatR(typeof(CreateAccountCommand).Assembly);
builder.Services.AddScoped<IBankingService, BankingService>();
builder.Services.AddScoped<IEncryptionService, AesEncryptionService>();
builder.Services.AddScoped<IAppDbContext>(sp =>
    sp.GetRequiredService<AppDbContext>());

// In-memory caching
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<ICacheService, CacheService>();

// Paystack
builder.Services.AddHttpClient<PaystackClient>();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token here."
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Admin password from User Secrets
var adminPassword = builder.Configuration["SeedAdmin:Password"]
    ?? throw new InvalidOperationException("SeedAdmin:Password is missing.");

// Seed roles & admin
using (var scope = app.Services.CreateScope())
{
    var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    foreach (var role in new[] { "Admin", "Teller", "Customer" })
    {
        if (!await roleMgr.RoleExistsAsync(role))
        {
            var roleResult = await roleMgr.CreateAsync(new IdentityRole(role));

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            }
        }
    }

    var adminEmail = "admin@bank.local";
    var admin = await userMgr.FindByEmailAsync(adminEmail);

    if (admin == null)
    {
        admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var createResult = await userMgr.CreateAsync(admin, adminPassword);

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
        }
    }

    // Ensure the administrator has the Admin role
    if (!await userMgr.IsInRoleAsync(admin, "Admin"))
    {
        var roleResult = await userMgr.AddToRoleAsync(admin, "Admin");

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

// Customer Registration
app.MapPost("/api/auth/register", async (
    RegisterRequest request,
    UserManager<ApplicationUser> userManager,
    JwtTokenService tokenService) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message = "Email and password are required."
        });
    }

    var email = request.Email.Trim();

    var user = new ApplicationUser
    {
        UserName = email,
        Email = email,
        EmailConfirmed = true
    };

    var result = await userManager.CreateAsync(user, request.Password);

    if (!result.Succeeded)
    {
        return Results.BadRequest(result.Errors);
    }

    var roleResult = await userManager.AddToRoleAsync(user, "Customer");

    if (!roleResult.Succeeded)
    {
        await userManager.DeleteAsync(user);
        return Results.BadRequest(roleResult.Errors);
    }

    var token = await tokenService.GenerateTokenAsync(user, userManager);

    return Results.Ok(new AuthResponse(
        token,
        user.Email!,
        "Customer"));
});

// Customer Login
app.MapPost("/api/auth/login", async (
    LoginRequest request,
    UserManager<ApplicationUser> userManager,
    JwtTokenService tokenService) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message = "Email and password are required."
        });
    }

    var email = request.Email.Trim();

    var user = await userManager.FindByEmailAsync(email);

    if (user == null ||
        !await userManager.CheckPasswordAsync(user, request.Password))
    {
        return Results.Unauthorized();
    }

    var roles = await userManager.GetRolesAsync(user);
    var role = roles.FirstOrDefault() ?? "Customer";

    var token = await tokenService.GenerateTokenAsync(
        user,
        userManager);

    return Results.Ok(new AuthResponse(
        token,
        user.Email!,
        role));
});

// Create account
app.MapPost("/api/accounts", async (
    IMediator mediator,
    string ownerUserId) =>
{
    var id = await mediator.Send(new CreateAccountCommand(ownerUserId));
    return Results.Ok(new { accountId = id });
}).RequireAuthorization(policy =>
    policy.RequireRole("Admin", "Teller"));

// Get account - with ownership protection
app.MapGet("/api/accounts/{id:guid}", async (
    Guid id,
    IMediator mediator,
    ICacheService cache,
    AppDbContext db,
    ClaimsPrincipal currentUser) =>
{
    var isStaff = currentUser.IsInRole("Admin") ||
                  currentUser.IsInRole("Teller");

    var ownerUserId = await db.AccountsDb
        .AsNoTracking()
        .Where(a => a.Id == id)
        .Select(a => a.OwnerUserId)
        .FirstOrDefaultAsync();

    if (ownerUserId == null)
    {
        return Results.NotFound(new
        {
            message = "Account not found."
        });
    }

    if (!isStaff)
    {
        var currentUserId = currentUser.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(currentUserId))
        {
            return Results.Unauthorized();
        }

        if (ownerUserId != currentUserId)
        {
            return Results.Forbid();
        }
    }

    var cacheKey = $"acct:{id}";

    var dto = await cache.GetOrSetAsync(
        cacheKey,
        () => mediator.Send(new GetAccountDetailsQuery(id)),
        TimeSpan.FromMinutes(2));

    return Results.Ok(dto);
}).RequireAuthorization();

// Account transactions - with ownership protection
app.MapGet("/api/accounts/{id:guid}/transactions", async (
    Guid id,
    int page,
    int pageSize,
    IMediator mediator,
    AppDbContext db,
    ClaimsPrincipal currentUser) =>
{
    var isStaff = currentUser.IsInRole("Admin") ||
                  currentUser.IsInRole("Teller");

    var ownerUserId = await db.AccountsDb
        .AsNoTracking()
        .Where(a => a.Id == id)
        .Select(a => a.OwnerUserId)
        .FirstOrDefaultAsync();

    if (ownerUserId == null)
    {
        return Results.NotFound(new
        {
            message = "Account not found."
        });
    }

    if (!isStaff)
    {
        var currentUserId = currentUser.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(currentUserId))
        {
            return Results.Unauthorized();
        }

        if (ownerUserId != currentUserId)
        {
            return Results.Forbid();
        }
    }

    var list = await mediator.Send(
        new GetTransactionsQuery(
            id,
            page <= 0 ? 1 : page,
            pageSize <= 0 ? 50 : Math.Min(pageSize, 100)));

    return Results.Ok(list);
}).RequireAuthorization();

// Deposit
app.MapPost("/api/transactions/deposit", async (
    IMediator mediator,
    Guid accountId,
    decimal amount,
    string? reference) =>
{
    await mediator.Send(new DepositCommand(accountId, amount, reference));
    return Results.Ok();
}).RequireAuthorization(policy =>
    policy.RequireRole("Admin", "Teller"));

// Withdraw
app.MapPost("/api/transactions/withdraw", async (
    IMediator mediator,
    Guid accountId,
    decimal amount,
    string? reference) =>
{
    await mediator.Send(new WithdrawCommand(accountId, amount, reference));
    return Results.Ok();
}).RequireAuthorization(policy =>
    policy.RequireRole("Admin", "Teller"));

// Transfer
app.MapPost("/api/transactions/transfer", async (
    IMediator mediator,
    Guid fromAccountId,
    Guid toAccountId,
    decimal amount,
    string? reference) =>
{
    await mediator.Send(
        new TransferCommand(fromAccountId, toAccountId, amount, reference));

    return Results.Ok();
}).RequireAuthorization(policy =>
    policy.RequireRole("Admin", "Teller"));

// Monthly statements - with ownership protection
app.MapGet("/api/statements/monthly", async (
    Guid accountId,
    int year,
    int month,
    IMediator mediator,
    AppDbContext db,
    ClaimsPrincipal currentUser) =>
{
    var isStaff = currentUser.IsInRole("Admin") ||
                  currentUser.IsInRole("Teller");

    var ownerUserId = await db.AccountsDb
        .AsNoTracking()
        .Where(a => a.Id == accountId)
        .Select(a => a.OwnerUserId)
        .FirstOrDefaultAsync();

    if (ownerUserId == null)
    {
        return Results.NotFound(new
        {
            message = "Account not found."
        });
    }

    if (!isStaff)
    {
        var currentUserId = currentUser.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(currentUserId))
        {
            return Results.Unauthorized();
        }

        if (ownerUserId != currentUserId)
        {
            return Results.Forbid();
        }
    }

    if (month < 1 || month > 12 || year < 1)
    {
        return Results.BadRequest(new
        {
            message = "A valid year and month are required."
        });
    }

    var list = await mediator.Send(
        new GetMonthlyStatementQuery(accountId, year, month));

    return Results.Ok(list);
}).RequireAuthorization();

// Paystack payment initialization
app.MapPost("/api/payments/deposit", async (
    PaystackClient client,
    string email,
    int amountKobo,
    string reference) =>
{
    if (!client.IsConfigured)
    {
        return Results.Problem(
            "Paystack is not configured.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    if (string.IsNullOrWhiteSpace(email) ||
        !email.Contains('@') ||
        amountKobo <= 0 ||
        string.IsNullOrWhiteSpace(reference) ||
        reference.Length < 8 ||
        reference.Length > 100)
    {
        return Results.BadRequest(new
        {
            message = "Invalid payment details."
        });
    }

    try
    {
        using var result = await client.InitializeTransactionAsync(
            email,
            amountKobo,
            reference);

        return Results.Ok(
            JsonSerializer.Deserialize<object>(
                result.RootElement.GetRawText()));
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "Payment provider is currently unavailable.",
            statusCode: StatusCodes.Status502BadGateway);
    }
}).RequireAuthorization();

app.Run();
