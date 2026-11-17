using Alpaca.Markets;

namespace AlpacaDashboard.Services;

public sealed record ClockInfo(bool IsOpen, DateTime NextOpenLocal, DateTime NextCloseLocal);

public sealed record AccountInfo(
    string AccountNumber, string Status,
    decimal? Equity, decimal Cash, decimal? BuyingPower,
    decimal? TodayChange, decimal? TodayChangePercent);

public sealed record PositionInfo(
    string Symbol, decimal Quantity, decimal AverageCost,
    decimal? MarketValue, decimal? ProfitLoss, decimal? ProfitLossPercent);

public sealed record WatchlistRow(
    string Symbol, decimal? Last, decimal? Sma20, decimal? Sma50,
    string Trend, IReadOnlyList<decimal> RecentCloses, string? Error);

public sealed record OrderInfo(
    string Symbol, string Side, decimal? Quantity, decimal FilledQuantity,
    decimal? FilledPrice, string Status, DateTime? SubmittedLocal);

/// <summary>
/// Wraps the Alpaca SDK clients. Always uses the PAPER environment.
/// </summary>
public sealed class AlpacaService : IDisposable
{
    private readonly IAlpacaTradingClient? _trading;
    private readonly IAlpacaDataClient? _data;

    public AlpacaService()
    {
        // Read paper API keys from environment variables (never hard-code keys).
        var keyId = ReadSetting("APCA_API_KEY_ID");
        var secret = ReadSetting("APCA_API_SECRET_KEY");
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(secret))
        {
            return;
        }

        var key = new SecretKey(keyId, secret);
        _trading = Alpaca.Markets.Environments.Paper.GetAlpacaTradingClient(key);
        _data = Alpaca.Markets.Environments.Paper.GetAlpacaDataClient(key);
    }

    // A terminal or Visual Studio opened before `setx` ran won't see the new variables,
    // so on Windows fall back to the saved user-level value.
    private static string? ReadSetting(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value) && OperatingSystem.IsWindows())
        {
            value = Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User);
        }
        return value?.Trim();
    }

    public bool HasKeys => _trading is not null && _data is not null;

    private IAlpacaTradingClient Trading =>
        _trading ?? throw new InvalidOperationException("API keys are not set.");

    private IAlpacaDataClient Data =>
        _data ?? throw new InvalidOperationException("API keys are not set.");

    public async Task<ClockInfo> GetClockAsync()
    {
        var clock = await Trading.GetClockAsync();
        return new ClockInfo(clock.IsOpen,
            clock.NextOpenUtc.ToLocalTime(), clock.NextCloseUtc.ToLocalTime());
    }

    public async Task<AccountInfo> GetAccountAsync()
    {
        var a = await Trading.GetAccountAsync();
        decimal? change = null, changePct = null;
        if (a.Equity is { } equity && a.LastEquity != 0)
        {
            change = equity - a.LastEquity;
            changePct = change / a.LastEquity;
        }

        return new AccountInfo(a.AccountNumber ?? "", a.Status.ToString(),
            a.Equity, a.TradableCash, a.BuyingPower, change, changePct);
    }

    public async Task<IReadOnlyList<PositionInfo>> GetPositionsAsync()
    {
        var positions = await Trading.ListPositionsAsync();
        return positions
            .Select(p => new PositionInfo(p.Symbol, p.Quantity, p.AverageEntryPrice,
                p.MarketValue, p.UnrealizedProfitLoss, p.UnrealizedProfitLossPercent))
            .OrderBy(p => p.Symbol)
            .ToList();
    }

    public async Task<WatchlistRow> GetWatchlistRowAsync(string symbol)
    {
        try
        {
            // Free plan: use the IEX feed, and stop the history 20 minutes ago.
            var request = new HistoricalBarsRequest(
                symbol,
                DateTime.UtcNow.AddDays(-120),
                DateTime.UtcNow.AddMinutes(-20),
                BarTimeFrame.Day)
            { Feed = MarketDataFeed.Iex };

            var bars = (await Data.ListHistoricalBarsAsync(request)).Items;
            var latest = await Data.GetLatestTradeAsync(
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

            var closes = bars.TakeLast(50).Select(b => b.Close).ToList();
            return new WatchlistRow(symbol, latest.Price, sma20, sma50, trend, closes, null);
        }
        catch (Exception ex)
        {
            return new WatchlistRow(symbol, null, null, null, "", [], ex.Message);
        }
    }

    public async Task<IReadOnlyList<OrderInfo>> GetRecentOrdersAsync(int count = 10)
    {
        var orders = await Trading.ListOrdersAsync(new ListOrdersRequest
        {
            OrderStatusFilter = OrderStatusFilter.All,
            LimitOrderNumber = count,
        });

        return orders
            .Select(o => new OrderInfo(o.Symbol ?? "", o.OrderSide.ToString() ?? "", o.Quantity,
                o.FilledQuantity, o.AverageFillPrice, o.OrderStatus.ToString(),
                o.SubmittedAtUtc?.ToLocalTime()))
            .ToList();
    }

    public async Task<string> PlaceMarketOrderAsync(string symbol, OrderSide side, long qty)
    {
        var order = await Trading.PostOrderAsync(side.Market(symbol, qty));
        return $"Order {order.OrderId} submitted. Status: {order.OrderStatus}";
    }

    private static decimal? SimpleMovingAverage(IReadOnlyList<IBar> bars, int days) =>
        bars.Count >= days ? bars.TakeLast(days).Average(b => b.Close) : null;

    public void Dispose()
    {
        _trading?.Dispose();
        _data?.Dispose();
    }
}
