# Banking Backend API

A banking backend API developed with C# and ASP.NET Core on .NET 10. It handles customer authentication, bank account management, financial transactions and monthly account statements.

## Technologies Used

- C# and .NET 10
- ASP.NET Core Minimal APIs
- Microsoft SQL Server
- Entity Framework Core
- JWT Authentication and Role-Based Authorization
- MediatR and CQRS
- Swagger / OpenAPI
- Serilog
- xUnit
- Paystack integration (optional)

## Main Features

### User Authentication
- Customer registration and login
- JWT-based authentication
- Role-based access for Admin, Teller and Customer

### Account Management
- Bank account creation
- Account details retrieval
- Account ownership validation

### Financial Transactions
- Deposits
- Withdrawals
- Transfers
- Transaction history

### Account Statements
- Monthly account statements
- Month and year validation
- Account ownership protection

### Payment Integration
- Optional Paystack payment initialisation
- Payment configuration checks
- Clear error responses when payment configuration is unavailable

## Project Structure

The solution is organised into separate projects:

- `src/Api` – API endpoints and application configuration.
- `src/Application` – Application operations, commands and queries.
- `src/Domain` – Banking entities and business rules.
- `src/Infrastructure` – Database operations, migrations and external integrations.
- `tests/UnitTests` – Automated tests.
- `docs` – Database documentation and SQL scripts.

The application follows a layered architecture and uses CQRS with MediatR to organise request handling.

## Requirements

Before running the application, you need:

- .NET 10 SDK
- Microsoft SQL Server
- Git
- Visual Studio 2022 or a compatible code editor

## Getting the Project

Clone the repository:

`git clone https://github.com/emmex-devz/BankingBackend.git`

Move into the project directory:

`cd BankingBackend`

Open `BankingBackend.sln` in Visual Studio.

## Local Configuration

The application uses the following configuration settings:

- `ConnectionStrings:Default` – SQL Server connection string.
- `Jwt:Key` – Secret key used to sign authentication tokens.
- `Jwt:Issuer` – JWT token issuer.
- `Jwt:Audience` – Intended token audience.
- `SeedAdmin:Password` – Password for the seeded administrator account.

Sensitive values should be stored using .NET User Secrets during local development. The User Secrets configuration is already defined in the API project.

## Database Setup

Configure the SQL Server connection string, JWT settings and administrator password using .NET User Secrets.

Apply the Entity Framework Core migrations from the solution directory using:

`dotnet ef database update --project src/Infrastructure/Infrastructure.csproj --startup-project src/Api/Api.csproj`

## Building and Testing

Build the solution:

`dotnet build`

Run the automated tests:

`dotnet test`

The latest local test run completed with 3 tests passed and 0 failures.

## Running the API

Start the application:

`dotnet run --project src/Api/Api.csproj --no-build --no-launch-profile --urls http://localhost:5055`

Open Swagger in your browser:

`http://localhost:5055/swagger`

## Available API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/auth/register` | Register a customer |
| POST | `/api/auth/login` | Authenticate a customer |
| POST | `/api/accounts` | Create a bank account |
| GET | `/api/accounts/{id:guid}` | Retrieve account details |
| GET | `/api/accounts/{id:guid}/transactions` | View account transactions |
| POST | `/api/transactions/deposit` | Deposit funds |
| POST | `/api/transactions/withdraw` | Withdraw funds |
| POST | `/api/transactions/transfer` | Transfer funds |
| GET | `/api/statements/monthly` | Generate a monthly statement |
| POST | `/api/payments/deposit` | Initialise a Paystack payment |

## Security

The application includes:

- JWT-based authentication.
- Role-based access control.
- Account ownership validation.
- Secure storage of development secrets through User Secrets.
- Encryption services.

## Payment Integration

Paystack integration is optional. The current implementation supports payment initialisation only. Payment verification, webhook processing and automatic account crediting after payment confirmation are not yet implemented.

## Current Development Status

The main banking API features are implemented, including authentication, account management, deposits, withdrawals, transfers and monthly statements.

Further improvements can include payment verification, webhook processing, expanded automated tests and additional banking features.

## Developer

**Maintainer:** Emmex-Devz

**GitHub Repository:** https://github.com/emmex-devz/BankingBackend
