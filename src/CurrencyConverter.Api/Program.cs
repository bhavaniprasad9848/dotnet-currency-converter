using CurrencyConverter.Models;
using CurrencyConverter.Services;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Typed HttpClient: IHttpClientFactory manages connection pooling for us.
var frankfurterUrl = builder.Configuration["Frankfurter:BaseUrl"] ?? "https://api.frankfurter.dev/v2/";
builder.Services.AddHttpClient<ExchangeRateService>(c => c.BaseAddress = new Uri(frankfurterUrl));
builder.Services.AddMemoryCache();
builder.Services.AddProblemDetails();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();
app.UseDefaultFiles();   // serves wwwroot/index.html at "/"
app.UseStaticFiles();

var rateCacheTime = TimeSpan.FromMinutes(10);

var api = app.MapGroup("/api");

// GET /api/convert?amount=100&from=USD&to=EUR
api.MapGet("/convert", async (decimal? amount, string? from, string? to,
                              ExchangeRateService rates, IMemoryCache cache, CancellationToken ct) =>
{
    var errors = new Dictionary<string, string[]>();
    if (amount is null || amount < 0) errors["amount"] = ["amount is required and must be 0 or more."];
    if (!Converter.IsValidCode(from))  errors["from"]   = ["from must be a 3-letter currency code, e.g. USD."];
    if (!Converter.IsValidCode(to))    errors["to"]     = ["to must be a 3-letter currency code, e.g. EUR."];
    if (errors.Count > 0) return Results.ValidationProblem(errors);

    return await Upstream(async () =>
    {
        var rate = await GetRateCached(from!, to!, rates, cache, ct);
        var result = new ConversionResult(amount!.Value, rate.Base.ToUpperInvariant(), rate.Quote.ToUpperInvariant(),
                                          rate.Rate, Converter.Apply(amount.Value, rate.Rate), rate.Date);
        return Results.Ok(result);
    });
})
.WithName("Convert");

// GET /api/rate/USD/EUR
api.MapGet("/rate/{from}/{to}", async (string from, string to,
                                       ExchangeRateService rates, IMemoryCache cache, CancellationToken ct) =>
{
    if (!Converter.IsValidCode(from) || !Converter.IsValidCode(to))
        return Results.Problem("Currency codes must be 3 letters, e.g. USD.", statusCode: StatusCodes.Status400BadRequest);

    return await Upstream(async () => Results.Ok(await GetRateCached(from, to, rates, cache, ct)));
});

// GET /api/currencies
api.MapGet("/currencies", async (ExchangeRateService rates, IMemoryCache cache, CancellationToken ct) =>
    await Upstream(async () =>
    {
        var list = await cache.GetOrCreateAsync("currencies", async e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
            return await rates.GetCurrenciesAsync(ct);
        });
        return Results.Ok(list!.Select(c => new { c.Code, c.Name, c.Symbol }));
    }));

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// ---- helpers ----

async Task<RateResponse> GetRateCached(string from, string to, ExchangeRateService rates, IMemoryCache cache, CancellationToken ct)
{
    var key = $"rate:{from.ToUpperInvariant()}:{to.ToUpperInvariant()}";
    return (await cache.GetOrCreateAsync(key, async e =>
    {
        e.AbsoluteExpirationRelativeToNow = rateCacheTime;
        return await rates.GetRateAsync(from, to, ct);
    }))!;
}

// Maps upstream (Frankfurter) failures to clean HTTP errors.
static async Task<IResult> Upstream(Func<Task<IResult>> action)
{
    try { return await action(); }
    catch (ExchangeRateException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest, title: "Invalid request");
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Problem("The exchange-rate service is unavailable. Try again shortly.",
                               statusCode: StatusCodes.Status503ServiceUnavailable, title: "Upstream unavailable");
    }
}

// Lets an integration-test project use WebApplicationFactory<Program>.
public partial class Program;
