using Alpaca.Markets;

// ------------------------------------------------------------
// AlpacaStarter - a simple starting point for the Alpaca .NET SDK.
// PAPER TRADING ONLY: this app always uses Environments.Paper (fake money).
// ------------------------------------------------------------

// Symbols to watch. Change these to whatever you want to follow.
string[] watchlist = { "SPY", "AAPL", "MSFT", "BND" };

// Read paper API keys from environment variables (never hard-code keys).
// A terminal or Visual Studio opened before `setx` ran won't see new variables,
// so on Windows fall back to the saved user-level value.
static string? ReadSetting(string name)
{
    var value = Environment.GetEnvironmentVariable(name);
    if (string.IsNullOrWhiteSpace(value) && OperatingSystem.IsWindows())
    {
        value = Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User);
    }
    return value?.Trim();
}

var keyId = ReadSetting("APCA_API_KEY_ID");
var secret = ReadSetting("APCA_API_SECRET_KEY");
if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(secret))
{
    Console.WriteLine("Set APCA_API_KEY_ID and APCA_API_SECRET_KEY to your PAPER account keys first.");
    return;
}

var key = new SecretKey(keyId, secret);
using var trading = Environments.Paper.GetAlpacaTradingClient(key);
using var data = Environments.Paper.GetAlpacaDataClient(key);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Alpaca Starter (PAPER) ===");
    Console.WriteLine("1) Market clock + account");
    Console.WriteLine("2) My positions");
    Console.WriteLine("3) Watchlist (price + 20/50-day averages)");
    Console.WriteLine("4) Place a PAPER market order");
    Console.WriteLine("Q) Quit");
    Console.Write("> ");

    var choice = Console.ReadLine()?.Trim().ToUpperInvariant();
    try
    {
        switch (choice)
        {
            case "1": await ShowAccountAsync(); break;
            case "2": await ShowPositionsAsync(); break;
            case "3": await ShowWatchlistAsync(); break;
            case "4": await PlacePaperOrderAsync(); break;
            case "Q": return;
            default: Console.WriteLine("Pick 1-4 or Q."); break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

async Task ShowAccountAsync()
{
    var clock = await trading.GetClockAsync();
    Console.WriteLine(clock.IsOpen
        ? $"Market is OPEN. Closes at {clock.NextCloseUtc.ToLocalTime():t}."
        : $"Market is CLOSED. Opens {clock.NextOpenUtc.ToLocalTime():ddd MMM d h:mm tt}.");

    var account = await trading.GetAccountAsync();
    Console.WriteLine($"Account:      {account.AccountNumber} ({account.Status})");
    Console.WriteLine($"Equity:       {account.Equity:C}");
    Console.WriteLine($"Cash:         {account.TradableCash:C}");
    Console.WriteLine($"Buying power: {account.BuyingPower:C}");

    if (account.Equity is { } equity && account.LastEquity != 0)
    {
        var change = equity - account.LastEquity;
        Console.WriteLine($"Today:        {change:C} ({change / account.LastEquity:P2})");
    }
}

async Task ShowPositionsAsync()
{
    var positions = await trading.ListPositionsAsync();
    if (positions.Count == 0)
    {
        Console.WriteLine("No open positions.");
        return;
    }

    Console.WriteLine($"{"Symbol",-8}{"Qty",10}{"Avg Cost",12}{"Value",14}{"P/L",14}{"P/L %",9}");
    foreach (var p in positions)
    {
        Console.WriteLine(
            $"{p.Symbol,-8}{p.Quantity,10:0.##}{p.AverageEntryPrice,12:C}{p.MarketValue,14:C}" +
            $"{p.UnrealizedProfitLoss,14:C}{p.UnrealizedProfitLossPercent,9:P2}");
    }
}

async Task ShowWatchlistAsync()
{
    Console.WriteLine($"{"Symbol",-8}{"Last",11}{"SMA20",11}{"SMA50",11}  Trend");
    foreach (var symbol in watchlist)
    {
        // Free plan: use the IEX feed, and stop the history 20 minutes ago.
        var request = new HistoricalBarsRequest(
            symbol,
            DateTime.UtcNow.AddDays(-120),
            DateTime.UtcNow.AddMinutes(-20),
            BarTimeFrame.Day)
        { Feed = MarketDataFeed.Iex };

        var bars = (await data.ListHistoricalBarsAsync(request)).Items;
        var latest = await data.GetLatestTradeAsync(
            new LatestMarketDataRequest(symbol) { Feed = MarketDataFeed.Iex });

        var sma20 = SimpleMovingAverage(bars, 20);
        var sma50 = SimpleMovingAverage(bars, 50);

        // A simple, descriptive trend label - replace with your own rules.
        var trend = (sma20, sma50) switch
        {
            ({ } s20, { } s50) when s20 > s50 => "20-day above 50-day",
            ({ } s20, { } s50) when s20 < s50 => "20-day below 50-day",
            _ => "not enough data",
        };

        Console.WriteLine(
            $"{symbol,-8}{latest.Price,11:C}{Fmt(sma20),11}{Fmt(sma50),11}  {trend}");
    }
}

async Task PlacePaperOrderAsync()
{
    Console.Write("Symbol: ");
    var symbol = Console.ReadLine()?.Trim().ToUpperInvariant();
    Console.Write("Buy or Sell (B/S): ");
    var sideText = Console.ReadLine()?.Trim().ToUpperInvariant();
    Console.Write("Whole shares: ");
    var qtyText = Console.ReadLine();

    if (string.IsNullOrEmpty(symbol) || sideText is not ("B" or "S") ||
        !long.TryParse(qtyText, out var qty) || qty <= 0)
    {
        Console.WriteLine("Invalid input - order not placed.");
        return;
    }

    var side = sideText == "B" ? OrderSide.Buy : OrderSide.Sell;
    Console.Write($"PAPER {side} {qty} {symbol} at market. Type YES to confirm: ");
    if (Console.ReadLine()?.Trim() != "YES")
    {
        Console.WriteLine("Cancelled.");
        return;
    }

    var order = await trading.PostOrderAsync(side.Market(symbol, qty));
    Console.WriteLine($"Order {order.OrderId} submitted. Status: {order.OrderStatus}");
}

static decimal? SimpleMovingAverage(IReadOnlyList<IBar> bars, int days) =>
    bars.Count >= days ? bars.TakeLast(days).Average(b => b.Close) : null;

static string Fmt(decimal? value) => value?.ToString("C") ?? "n/a";
