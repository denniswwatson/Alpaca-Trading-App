# AlpacaStarter

A small .NET 10 console app built on the Alpaca .NET SDK (`Alpaca.Markets` 8.0.1).
It is hard-wired to **paper trading** (fake money).

## Setup

1. Create a free account at alpaca.markets and generate **Paper** API keys.
2. Set your keys as environment variables:

   **Windows (PowerShell):**
   ```powershell
   setx APCA_API_KEY_ID "your-paper-key-id"
   setx APCA_API_SECRET_KEY "your-paper-secret"
   ```
   Open a new terminal or restart Visual Studio after running `setx`.

3. Run the app:
   ```
   dotnet run
   ```

## Menu

1. **Market clock + account:** shows whether the market is open, plus your equity, cash, and today's change
2. **Positions:** lists your holdings with profit/loss
3. **Watchlist:** shows the last price and 20/50-day moving averages (edit `watchlist` in Program.cs)
4. **Paper order:** places a market order with fake money after you type YES

## Web dashboard

There is also a Blazor web dashboard in the `Dashboard/` folder. It uses the same paper keys.

```
cd Dashboard
dotnet run
```

Then open http://localhost:5080. In Visual Studio, set **AlpacaDashboard** as the startup project.

The dashboard shows:
- Account tiles (equity, today's change, cash, buying power) and market open/closed status
- Positions with profit/loss
- Watchlist with last price, 20/50-day averages, trend, and a 50-day sparkline (add or remove symbols in the page)
- A paper market order form with a confirm step
- Your 10 most recent orders
- A Refresh button and optional 30-second auto-refresh

## Build notes

How it works, written up on my site:

- [A paper trading dashboard in .NET 10 with Alpaca and Blazor](https://denniswwatson.com/alpaca-paper-trading-dotnet/): setup, market data and moving averages
- [Placing and tracking Alpaca paper orders in C#](https://denniswwatson.com/alpaca-orders-positions-dotnet/): orders, fills and positions

By [Dennis W. Watson](https://denniswwatson.com/).

## Notes

- Uses the free IEX data feed, so it works on Alpaca's free plan.
- The trend label is only a simple example. Replace it with your own rules.
- Keep your API keys out of source control.
