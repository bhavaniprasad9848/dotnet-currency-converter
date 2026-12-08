# 💱 .NET Currency Converter

A .NET 8 solution that converts currencies using live rates from the free [Frankfurter API](https://frankfurter.dev) (no API key). It ships two front ends over one shared library:

- **Console app**: interactive menu or one-line commands
- **ASP.NET Core Minimal API**: REST endpoints plus a small web page

No NuGet packages are required.

## Solution structure
```
CurrencyConverter.sln
src/
├── CurrencyConverter.Core/          # class library (shared logic)
│   ├── Models/ApiModels.cs          # API response + result types
│   └── Services/
│       ├── ExchangeRateService.cs   # HttpClient calls to Frankfurter
│       └── Converter.cs             # parsing, validation, rounding
├── CurrencyConverter.Console/       # console front end
│   └── Program.cs
└── CurrencyConverter.Api/           # Minimal API front end
    ├── Program.cs                   # endpoints, caching, error handling
    ├── appsettings.json             # Frankfurter base URL
    └── wwwroot/index.html           # browser UI that calls the API
```

## Requirements
- [.NET 8 SDK](https://dotnet.microsoft.com/download) (check with `dotnet --version`)

## Run the web API
```bash
dotnet run --project src/CurrencyConverter.Api
```
Then open **http://localhost:5080** for the web page, or call the API directly:

| Method | Endpoint | Example |
|---|---|---|
| GET | `/api/convert?amount=&from=&to=` | `/api/convert?amount=100&from=USD&to=INR` |
| GET | `/api/rate/{from}/{to}` | `/api/rate/EUR/USD` |
| GET | `/api/currencies` | `/api/currencies` |
| GET | `/health` | `/health` |

Example response:
```json
{ "amount": 100, "from": "USD", "to": "INR", "rate": 84.12, "converted": 8412.00, "date": "2026-12-08" }
```

Errors use standard **ProblemDetails** JSON:
- `400` for bad input or an unknown currency
- `503` if the rates service is unreachable

### What's inside the API
- **Typed `HttpClient`** registered with `IHttpClientFactory` (`AddHttpClient<ExchangeRateService>`)
- **`IMemoryCache`**: rates cached 10 min, currency list 12 h
- **Validation**: returns `ValidationProblem` with per-field errors
- **Global exception handler + ProblemDetails**
- **CORS** enabled, so a separate React or other front end can call it
- **Configurable upstream URL** (`Frankfurter:BaseUrl`), handy for tests
- `public partial class Program` exposed for `WebApplicationFactory` integration tests

## Run the console app
```bash
dotnet run --project src/CurrencyConverter.Console                    # menu
dotnet run --project src/CurrencyConverter.Console -- 100 USD INR     # one-shot
dotnet run --project src/CurrencyConverter.Console -- list            # currencies
```

## Ideas to extend
- xUnit tests: unit tests for `Converter`, plus integration tests with `WebApplicationFactory<Program>`
- Swagger UI (`Swashbuckle.AspNetCore`)
- Dockerfile + deploy to Azure App Service or Render
- Conversion history stored with EF Core + SQLite
