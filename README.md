# Banking Backend API

A banking backend application built with ASP.NET Core and .NET 10. It provides core banking operations, user management, account management, transaction processing and monthly statements.

## Technologies

- .NET 10 / ASP.NET Core Web API
- C#
- SQL Server
- Entity Framework Core
- ASP.NET Core Identity
- JWT authentication and role-based authorisation
- CQRS and MediatR
- In-memory distributed caching
- Serilog
- Paystack integration (optional)
- Swagger / OpenAPI
- xUnit

## Project Architecture

The solution follows a layered architecture:

- **Domain:** Core banking entities and business rules.
- **Application:** Banking operations, commands, queries and application logic.
- **Infrastructure:** Database access, persistence, encryption, caching and external services.
- **API:** HTTP endpoints and application configuration.
- **UnitTests:** Automated tests for selected application components.

## Main Features

- Customer registration
- Bank account creation and account details
- Account transaction history
- Deposits
- Withdrawals
- Transfers between accounts
- Monthly account statements
- Role-based access for Admin, Teller and Customer
- Encrypted sensitive data
- Account details caching
- Optional Paystack payment initialisation

## Requirements

- .NET 10 SDK
- SQL Server Express or another supported SQL Server instance
- SQL Server Management Studio (optional)
- Git

## Getting Started

### 1. Clone the repository

```bash
git clone YOUR_GITHUB_REPOSITORY_URL
cd BankingBackend-main
```

### 2. Configure the database

The application uses SQL Server.

Create a database connection string for your SQL Server instance. For example:

```text
Server=YOUR_SERVER_NAME;Database=BankingBackendDB;Trusted_Connection=True;TrustServerCertificate=True;
```

Initialise User Secrets:

```bash
dotnet user-secrets init --project src/Api/Api.csproj
```

Configure the database connection:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "YOUR_CONNECTION_STRING" --project src/Api/Api.csproj
```

### 3. Configure application secrets

Set the following values using .NET User Secrets:

- `Jwt:Key`
- `Jwt:Issuer`
- `Jwt:Audience`
- `Encryption:Key`
- `SeedAdmin:Password`

Use strong, randomly generated keys and passwords. Never commit real secrets to source control.

The application also seeds an administrator account with the email address:

```text
admin@bank.local
```

Set its password through `SeedAdmin:Password` in User Secrets.

### 4. Apply database migrations

From the solution directory, run:

```bash
dotnet ef database update --project src/Infrastructure/Infrastructure.csproj --startup-project src/Api/Api.csproj
```

### 5. Build the solution

```bash
dotnet restore
dotnet build
```

### 6. Run the API

```bash
dotnet run --project src/Api/Api.csproj
```

When the API starts, open its Swagger documentation using the local address displayed by the application.

For example:

```text
http://localhost:5055/swagger
```

### 7. Run automated tests

```bash
dotnet test
```

## API Operations

The API includes endpoints for:

| Operation | Endpoint |
|---|---|
| Customer registration | `POST /api/auth/register` |
| Create bank account | `POST /api/accounts` |
| Get account details | `GET /api/accounts/{id}` |
| Get account transactions | `GET /api/accounts/{id}/transactions` |
| Deposit | `POST /api/transactions/deposit` |
| Withdraw | `POST /api/transactions/withdraw` |
| Transfer | `POST /api/transactions/transfer` |
| Monthly statement | `GET /api/statements/monthly` |
| Initialise Paystack payment | `POST /api/payments/deposit` |

Consult Swagger for the available request parameters and response details.

## Security

- ASP.NET Core Identity for user management.
- JWT bearer authentication.
- Role-based authorisation.
- Sensitive data encryption.
- Database connection strings and application secrets stored outside source control using User Secrets.

## Caching

The project currently uses in-memory distributed caching for account detail reads. Redis is not required for the current local development configuration.

## Payment Integration

Paystack integration is included as an optional feature. A valid Paystack secret key must be configured before using the payment endpoint.

Configure it through User Secrets:

```bash
dotnet user-secrets set "Paystack:SecretKey" "YOUR_PAYSTACK_SECRET_KEY" --project src/Api/Api.csproj
```

## Repository Structure

```text
BankingBackend-main/
│
├── BankingBackend.sln
├── README.md
├── docker-compose.yml
├── docs/
│
├── src/
│   ├── Api/
│   ├── Application/
│   ├── Domain/
│   └── Infrastructure/
│
└── tests/
    └── UnitTests/
```

## Current Test Status

The automated test suite has been executed successfully:

- Total tests: 3
- Passed: 3
- Failed: 0

## Development Notes

This project is intended as a banking backend demonstration and development project. It is not presented as a production-ready banking platform.

Further development can include expanded integration testing, payment webhook processing, additional validation, monitoring and deployment configuration.
