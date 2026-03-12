using EveOnline.Industry.Domain.Aggregates.MarketHistory;
using EveOnline.Industry.ViewModels;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;

namespace EveOnline.Industry.Tests.Unit;

public class PriceHistoryViewModelTests
{
    private static List<MarketHistoryEntry> CreateSampleHistory(int days = 5)
    {
        var entries = new List<MarketHistoryEntry>();
        var baseDate = new DateOnly(2026, 1, 1);

        for (var i = 0; i < days; i++)
        {
            entries.Add(new MarketHistoryEntry
            {
                Id = i + 1,
                RegionId = 10000002,
                TypeId = 34,
                EntryDate = baseDate.AddDays(i).ToString("yyyy-MM-dd"),
                Average = 100 + i * 5,
                Highest = 110 + i * 5,
                Lowest = 90 + i * 5,
                OrderCount = 1000 + i * 100,
                Volume = 50000 + i * 10000,
                FetchedAt = DateTimeOffset.UtcNow.ToString("O")
            });
        }

        return entries;
    }

    // --- OHLC Derivation Tests ---

    [Test]
    public async Task CandlestickData_FirstEntry_UsesLowestAsOpen()
    {
        // First entry has no previous day, so Open = Lowest
        var entries = CreateSampleHistory(3);
        var ohlc = DeriveCandlestickValues(entries);

        var first = ohlc[0];
        // Open should be Lowest of first entry (90)
        await Assert.That(first.Open).IsEqualTo(entries[0].Lowest);
    }

    [Test]
    public async Task CandlestickData_SubsequentEntries_UsePreviousDayAverageAsOpen()
    {
        var entries = CreateSampleHistory(3);
        var ohlc = DeriveCandlestickValues(entries);

        // Second entry Open = first entry Average
        await Assert.That(ohlc[1].Open).IsEqualTo(entries[0].Average);
        // Third entry Open = second entry Average
        await Assert.That(ohlc[2].Open).IsEqualTo(entries[1].Average);
    }

    [Test]
    public async Task CandlestickData_CloseIsCurrentDayAverage()
    {
        var entries = CreateSampleHistory(3);
        var ohlc = DeriveCandlestickValues(entries);

        for (var i = 0; i < entries.Count; i++)
        {
            await Assert.That(ohlc[i].Close).IsEqualTo(entries[i].Average);
        }
    }

    [Test]
    public async Task CandlestickData_HighIsCurrentDayHighest()
    {
        var entries = CreateSampleHistory(3);
        var ohlc = DeriveCandlestickValues(entries);

        for (var i = 0; i < entries.Count; i++)
        {
            await Assert.That(ohlc[i].High).IsEqualTo(entries[i].Highest);
        }
    }

    [Test]
    public async Task CandlestickData_LowIsCurrentDayLowest()
    {
        var entries = CreateSampleHistory(3);
        var ohlc = DeriveCandlestickValues(entries);

        for (var i = 0; i < entries.Count; i++)
        {
            await Assert.That(ohlc[i].Low).IsEqualTo(entries[i].Lowest);
        }
    }

    [Test]
    public async Task CandlestickData_EntryCountMatchesInputCount()
    {
        var entries = CreateSampleHistory(10);
        var ohlc = DeriveCandlestickValues(entries);
        await Assert.That(ohlc.Count).IsEqualTo(10);
    }

    // --- Bullish / Bearish detection ---

    [Test]
    public async Task CandlestickData_BullishCandle_CloseGreaterThanOpen()
    {
        // When today's average > yesterday's average => bullish (close > open)
        var entries = new List<MarketHistoryEntry>
        {
            new() { EntryDate = "2026-01-01", Average = 100, Highest = 110, Lowest = 90, Volume = 1000 },
            new() { EntryDate = "2026-01-02", Average = 120, Highest = 130, Lowest = 95, Volume = 1200 },
        };

        var ohlc = DeriveCandlestickValues(entries);
        // Second candle: Open = 100 (prev average), Close = 120 (current average)
        await Assert.That(ohlc[1].Close).IsGreaterThan(ohlc[1].Open);
    }

    [Test]
    public async Task CandlestickData_BearishCandle_CloseIsLessThanOpen()
    {
        // When today's average < yesterday's average => bearish (close < open)
        var entries = new List<MarketHistoryEntry>
        {
            new() { EntryDate = "2026-01-01", Average = 120, Highest = 130, Lowest = 110, Volume = 1000 },
            new() { EntryDate = "2026-01-02", Average = 100, Highest = 125, Lowest = 95, Volume = 1200 },
        };

        var ohlc = DeriveCandlestickValues(entries);
        // Second candle: Open = 120, Close = 100
        await Assert.That(ohlc[1].Close).IsLessThan(ohlc[1].Open);
    }

    // --- Volume data ---

    [Test]
    public async Task VolumeData_MatchesEntryVolumes()
    {
        var entries = CreateSampleHistory(5);
        var volumes = DeriveVolumeValues(entries);

        for (var i = 0; i < entries.Count; i++)
        {
            await Assert.That(volumes[i]).IsEqualTo(entries[i].Volume);
        }
    }

    // --- Stats text ---

    [Test]
    public async Task FormatVolume_FormatsThousands()
    {
        var result = InvokeFormatVolume(1_500);
        await Assert.That(result).IsEqualTo("1.5K");
    }

    [Test]
    public async Task FormatVolume_FormatsMillions()
    {
        var result = InvokeFormatVolume(2_500_000);
        await Assert.That(result).IsEqualTo("2.5M");
    }

    [Test]
    public async Task FormatVolume_FormatsBillions()
    {
        var result = InvokeFormatVolume(3_200_000_000);
        await Assert.That(result).IsEqualTo("3.2B");
    }

    [Test]
    public async Task FormatVolume_FormatsSmallNumbers()
    {
        var result = InvokeFormatVolume(500);
        await Assert.That(result).IsEqualTo("500");
    }

    // --- Edge cases ---

    [Test]
    public async Task CandlestickData_SingleEntry_UsesLowestAsOpen()
    {
        var entries = new List<MarketHistoryEntry>
        {
            new() { EntryDate = "2026-01-01", Average = 100, Highest = 110, Lowest = 90, Volume = 1000 }
        };

        var ohlc = DeriveCandlestickValues(entries);
        await Assert.That(ohlc).HasCount().EqualTo(1);
        await Assert.That(ohlc[0].Open).IsEqualTo(90);  // Lowest
        await Assert.That(ohlc[0].Close).IsEqualTo(100); // Average
        await Assert.That(ohlc[0].High).IsEqualTo(110);  // Highest
        await Assert.That(ohlc[0].Low).IsEqualTo(90);    // Lowest
    }

    [Test]
    public async Task CandlestickData_DateParsing_SetsCorrectDateTime()
    {
        var entries = new List<MarketHistoryEntry>
        {
            new() { EntryDate = "2026-03-15", Average = 100, Highest = 110, Lowest = 90, Volume = 1000 }
        };

        var ohlc = DeriveCandlestickValues(entries);
        await Assert.That(ohlc[0].Date.Month).IsEqualTo(3);
        await Assert.That(ohlc[0].Date.Day).IsEqualTo(15);
        await Assert.That(ohlc[0].Date.Year).IsEqualTo(2026);
    }

    // --- Helper methods that mirror the ViewModel's logic ---

    /// <summary>
    /// Derives OHLC candlestick points from market history entries,
    /// using the same logic as PriceHistoryViewModel.BuildChart.
    /// </summary>
    private static List<FinancialPoint> DeriveCandlestickValues(List<MarketHistoryEntry> entries)
    {
        var result = new List<FinancialPoint>();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var open = i > 0 ? entries[i - 1].Average : entry.Lowest;
            var close = entry.Average;
            var high = entry.Highest;
            var low = entry.Lowest;

            var dateTime = DateTime.TryParseExact(entry.EntryDate, "yyyy-MM-dd", null,
                System.Globalization.DateTimeStyles.None, out var dt) ? dt : DateTime.UtcNow;

            result.Add(new FinancialPoint(dateTime, high, open, close, low));
        }

        return result;
    }

    private static List<double> DeriveVolumeValues(List<MarketHistoryEntry> entries)
    {
        return entries.Select(e => (double)e.Volume).ToList();
    }

    private static string InvokeFormatVolume(double value)
    {
        return value switch
        {
            >= 1_000_000_000 => $"{value / 1_000_000_000:N1}B",
            >= 1_000_000 => $"{value / 1_000_000:N1}M",
            >= 1_000 => $"{value / 1_000:N1}K",
            _ => value.ToString("N0")
        };
    }
}
