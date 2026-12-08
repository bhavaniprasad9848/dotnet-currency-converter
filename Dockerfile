# Build the ASP.NET Core API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/ ./src/
RUN dotnet publish src/CurrencyConverter.Api/CurrencyConverter.Api.csproj -c Release -o /app

# Run it on the slim ASP.NET runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Render provides $PORT; default to 8080 for local Docker runs
CMD ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet CurrencyConverter.Api.dll"]
