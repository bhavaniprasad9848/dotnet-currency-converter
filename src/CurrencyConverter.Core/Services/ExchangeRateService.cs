using System.Net.Http.Json;
using CurrencyConverter.Models;

namespace CurrencyConverter.Services;

/// <summary>
/// Talks to the free Frankfurter API (https://frankfurter.dev). No API key required.
/// </summary>
public sealed class ExchangeRateService
{
    private const string BaseUrl = "https://api.frankfurter.dev/v2/";

    private readonly HttpClient _http;
    private List<CurrencyInfo>? _currencyCache;

    public ExchangeRateService(HttpClient? http = null)
    {
        _http = http ?? new HttpClient();
        _http.BaseAddress ??= new Uri(BaseUrl);
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    /// <summary>Gets the exchange rate for 1 unit of <paramref name="from"/> in <paramref name="to"/>.</summary>
    public async Task<RateResponse> GetRateAsync(string from, string to, CancellationToken ct = default)
    {
        from = from.Trim().ToUpperInvariant();
        to = to.Trim().ToUpperInvariant();

        if (from == to)
            return new RateResponse { Base = from, Quote = to, Rate = 1m, Date = DateTime.UtcNow.ToString("yyyy-MM-dd") };

        using var response = await _http.GetAsync($"rate/{from.ToLowerInvariant()}/{to.ToLowerInvariant()}", ct);

        if (!response.IsSuccessStatusCode)
        {
            ApiError? error = null;
            try { error = await response.Content.ReadFromJsonAsync<ApiError>(cancellationToken: ct); }
            catch { /* body was not JSON */ }

            throw new ExchangeRateException(
                error?.Message is { Length: > 0 } msg ? msg : $"API returned {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        return await response.Content.ReadFromJsonAsync<RateResponse>(cancellationToken: ct)
               ?? throw new ExchangeRateException("Empty response from the API.");
    }

    /// <summary>Converts an amount between two currencies.</summary>
    public async Task<ConversionResult> ConvertAsync(decimal amount, string from, string to, CancellationToken ct = default)
    {
        var rate = await GetRateAsync(from, to, ct);
        var converted = Converter.Apply(amount, rate.Rate);
        return new ConversionResult(amount, rate.Base.ToUpperInvariant(), rate.Quote.ToUpperInvariant(), rate.Rate, converted, rate.Date);
    }

    /// <summary>Returns the list of regular (fiat) currencies, cached after the first call.</summary>
    public async Task<IReadOnlyList<CurrencyInfo>> GetCurrenciesAsync(CancellationToken ct = default)
    {
        if (_currencyCache is not null) return _currencyCache;

        var all = await _http.GetFromJsonAsync<List<CurrencyInfo>>("currencies", ct) ?? new();
        _currencyCache = all
            .Where(c => c.Type.Equals("currency", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.Code)
            .ToList();
        return _currencyCache;
    }
}

public sealed class ExchangeRateException(string message) : Exception(message);
