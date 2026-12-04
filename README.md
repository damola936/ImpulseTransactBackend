# ImpulseTransactBackend

Back-end API for Impulse Transact built in .NET 10 (ASP.NET Core Minimal APIs), featuring JWT authentication, AES-256-GCM payload encryption, SQLite persistence with Entity Framework Core, currency conversion via the Frankfurter API, and Scalar OpenAPI documentation.

## Tech Stack

- **.NET 10** (`net10.0`) — ASP.NET Core Minimal APIs
- **Entity Framework Core 10** with **SQLite**
- **JWT Bearer Authentication** (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- **OpenAPI & Scalar** (`Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`)
- **External Exchange Rates**: [Frankfurter API](https://api.frankfurter.dev/)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/damola936/ImpulseTransactBackend.git
cd ImpulseTransactBackend
```

### 2. Restore dependencies

```bash
dotnet restore
```

### 3. Configure secrets & settings

The project has `UserSecretsId` configured in `Impulse Transact/Impulse Transact.csproj` so sensitive keys stay out of source control.

Set your local secrets from the repository root:

```bash
# 1. JWT signing key (use a strong secret, at least 32 characters for HS256)
dotnet user-secrets set "Jwt:Key" "your-super-secret-jwt-signing-key-min-32-chars" --project "Impulse Transact"

# 2. AES-256-GCM payload encryption key (64 hex characters = 32 bytes)
dotnet user-secrets set "PayloadEncryption:KeyHex" "<64-char-hex-key>" --project "Impulse Transact"
```

To generate a cryptographically secure 64-character hex key in PowerShell:

```powershell
[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).ToLower()
```

Non-sensitive defaults live in `Impulse Transact/appsettings.json`:

| Setting | Default Value | Description |
| --- | --- | --- |
| `ConnectionStrings:ImpulseTransactDb` | `Data Source=impulse-transact.db` | SQLite database file path |
| `Jwt:Issuer` | `Impulse_Transact` | JWT token issuer |
| `Jwt:Audience` | `Impulse_transact_Clients` | JWT token audience |
| `Jwt:ExpiryMinutes` | `60` | Access token lifetime in minutes |

> **Note:** In production/deployment environments, configure `Jwt__Key` and `PayloadEncryption__KeyHex` as environment variables (or via your host's secret manager).

### 4. Run the application

```bash
dotnet run --project "Impulse Transact" --launch-profile https
```

Or using HTTP only:

```bash
dotnet run --project "Impulse Transact" --launch-profile http
```

Default local URLs (from `Impulse Transact/Properties/launchSettings.json`):
- **HTTPS:** `https://localhost:7200`
- **HTTP:** `http://localhost:5072`

## Database & Initial Seed Data

On startup, `app.MigrateDb()` automatically applies pending EF Core migrations and creates the SQLite database (`impulse-transact.db`).

If no users exist in the database, an initial administrator account is seeded automatically:
- **Email:** `admin01@impulsetransactgroup.com`
- **Password:** `admin123`
- **Seeded Account:** Savings account (`1234567890`, currency `Naira`, initial balance `100,000,000`)

> **Important:** Change or remove the seeded admin credentials before deploying to a live environment.

To create or apply EF Core migrations manually during development:

```bash
dotnet ef migrations add <MigrationName> --project "Impulse Transact"
dotnet ef database update --project "Impulse Transact"
```

## API Documentation & Endpoints

Once running, inspect and test the API using:
- **Scalar UI:** `https://localhost:7200/scalar/v1`
- **OpenAPI Spec:** `https://localhost:7200/openapi/v1.json`

### Route Groups

| Group | Base Route | Auth Required |
| --- | --- | --- |
| Authentication | `/api/auth` | No (`/login`, `/signup`) |
| Users | `/api/users` | Yes (Bearer JWT) |
| Accounts | `/api/accounts` | Yes (Bearer JWT) |
| Transactions | `/api/transactions` | Yes (Bearer JWT) |
| Files | `/api/files` | Yes (Bearer JWT) |

### Payload Encryption Middleware

`PayloadEncryptionMiddleware` uses AES-256-GCM (`PayloadEncryption:KeyHex`) to:
- Decrypt incoming JSON request bodies wrapped in `{ "payload": "<base64>" }` (`nonce(12) + ciphertext + tag(16)`).
- Encrypt outgoing `application/json` responses into `{ "payload": "<base64>" }`.
- Bypass encryption for OpenAPI/Scalar routes (`/openapi`, `/scalar`).

## Project Structure

```text
Impulse Transact.slnx
└── Impulse Transact/
    ├── Data/          # EF Core DbContext & migration/seeding extensions
    ├── DTOs/          # Request/response data transfer objects
    ├── Endpoints/     # Minimal API endpoint definitions
    ├── Enums/         # Domain enums
    ├── Middleware/    # AES-256-GCM payload encryption middleware
    ├── Migrations/    # EF Core database migrations
    ├── Models/        # Entity models
    ├── Properties/    # Launch settings
    ├── Services/      # Business logic, auth, tokens, files, currency conversion
    ├── appsettings.json
    ├── Impulse Transact.csproj
    └── Program.cs
```

