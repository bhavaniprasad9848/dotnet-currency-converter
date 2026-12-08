using System.Globalization;
using CurrencyConverter.Services;

var service = new ExchangeRateService();

// ---- Quick mode: dotnet run -- 100 USD EUR ----
if (args.Length == 3)
{
    return await RunOnce(args[0], args[1], args[2]);
}
if (args.Length == 1 && args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
{
    await ListCurrencies();
    return 0;
}
if (args.Length > 0)
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run                     interactive menu");
    Console.WriteLine("  dotnet run -- 100 USD EUR      convert once");
    Console.WriteLine("  dotnet run -- list             list currencies");
    return 1;
}

// ---- Interactive mode ----
Console.WriteLine("==============================");
Console.WriteLine("   💱 .NET Currency Converter");
Console.WriteLine("==============================");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1) Convert currency");
    Console.WriteLine("2) List supported currencies");
    Console.WriteLine("3) Exit");
    Console.Write("Choose an option: ");

    switch (Console.ReadLine()?.Trim())
    {
        case "1":
            var amount = Prompt("Amount: ");
            var from = Prompt("From currency (e.g. USD): ");
            var to = Prompt("To currency (e.g. INR): ");
            await RunOnce(amount, from, to);
            break;
        case "2":
            await ListCurrencies();
            break;
        case "3":
        case null:
            Console.WriteLine("Goodbye!");
            return 0;
        default:
            Console.WriteLine("Please choose 1, 2 or 3.");
            break;
    }
}

// ---- Helpers ----
async Task<int> RunOnce(string amountText, string from, string to)
{
    if (!Converter.TryParseAmount(amountText, out var amount))
    {
        WriteError($"'{amountText}' is not a valid amount.");
        return 1;
    }
    if (!Converter.IsValidCode(from) || !Converter.IsValidCode(to))
    {
        WriteError("Currency codes must be 3 letters, like USD or EUR.");
        return 1;
    }

    try
    {
        var r = await service.ConvertAsync(amount, from, to);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"{r.Amount.ToString("N2", CultureInfo.InvariantCulture)} {r.From} = " +
                          $"{r.Converted.ToString("N2", CultureInfo.InvariantCulture)} {r.To}");
        Console.ResetColor();
        Console.WriteLine($"(1 {r.From} = {r.Rate} {r.To}, rate date {r.Date})");
        return 0;
    }
    catch (ExchangeRateException ex) { WriteError(ex.Message); }
    catch (HttpRequestException ex)  { WriteError($"Network error: {ex.Message}"); }
    catch (TaskCanceledException)    { WriteError("The request timed out. Try again."); }
    return 1;
}

async Task ListCurrencies()
{
    try
    {
        var list = await service.GetCurrenciesAsync();
        Console.WriteLine($"{list.Count} currencies:");
        foreach (var c in list)
            Console.WriteLine($"  {c.Code}  {c.Name}{(string.IsNullOrEmpty(c.Symbol) ? "" : $" ({c.Symbol})")}");
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        WriteError($"Could not load currencies: {ex.Message}");
    }
}

static string Prompt(string label)
{
    Console.Write(label);
    return Console.ReadLine() ?? "";
}

static void WriteError(string message)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Error: {message}");
    Console.ResetColor();
}
