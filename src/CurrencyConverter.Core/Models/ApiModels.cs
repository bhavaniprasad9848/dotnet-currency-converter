using System.Text.Json.Serialization;

namespace CurrencyConverter.Models;

/// <summary>Response from GET /v2/rate/{base}/{quote}.</summary>
public sealed class RateResponse
{
    [JsonPropertyName("date")]  public string Date  { get; set; } = "";
    [JsonPropertyName("base")]  public string Base  { get; set; } = "";
    [JsonPropertyName("quote")] public string Quote { get; set; } = "";
    [JsonPropertyName("rate")]  public decimal Rate { get; set; }
}

/// <summary>One entry from GET /v2/currencies.</summary>
public sealed class CurrencyInfo
{
    [JsonPropertyName("iso_code")] public string Code { get; set; } = "";
    [JsonPropertyName("name")]     public string Name { get; set; } = "";
    [JsonPropertyName("symbol")]   public string? Symbol { get; set; }
    [JsonPropertyName("type")]     public string Type { get; set; } = "";
}

/// <summary>Error body returned by the API (e.g. 422 invalid currency).</summary>
public sealed class ApiError
{
    [JsonPropertyName("status")]  public int Status { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = "";
}

/// <summary>Result of a conversion.</summary>
public sealed record ConversionResult(
    decimal Amount, string From, string To, decimal Rate, decimal Converted, string Date);
