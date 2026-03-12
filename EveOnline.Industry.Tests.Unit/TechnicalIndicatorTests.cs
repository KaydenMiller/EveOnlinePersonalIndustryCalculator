using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.Tests.Unit;

public class TechnicalIndicatorTests
{
    // Sample price data: a simple uptrend with some variation
    private static double[] SamplePrices(int count = 30)
    {
        var prices = new double[count];
        for (var i = 0; i < count; i++)
            prices[i] = 100 + i * 2 + Math.Sin(i) * 5; // trending up with oscillation
        return prices;
    }

    private static double[] SampleHighs(int count = 30)
    {
        var prices = SamplePrices(count);
        return prices.Select(p => p + 5).ToArray();
    }

    private static double[] SampleLows(int count = 30)
    {
        var prices = SamplePrices(count);
        return prices.Select(p => p - 5).ToArray();
    }

    private static double[] SampleVolumes(int count = 30)
    {
        var vols = new double[count];
        for (var i = 0; i < count; i++)
            vols[i] = 10000 + i * 500;
        return vols;
    }

    // ── SMA Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Sma_OutputLengthMatchesInput()
    {
        var prices = SamplePrices();
        var sma = TechnicalIndicators.Sma(prices, 5);
        await Assert.That(sma.Length).IsEqualTo(prices.Length);
    }

    [Test]
    public async Task Sma_FirstPeriodMinusOneValues_AreNaN()
    {
        var prices = SamplePrices();
        var sma = TechnicalIndicators.Sma(prices, 5);

        for (var i = 0; i < 4; i++)
            await Assert.That(double.IsNaN(sma[i])).IsTrue();
    }

    [Test]
    public async Task Sma_AtPeriodIndex_IsAverageOfFirstNValues()
    {
        var prices = new double[] { 10, 20, 30, 40, 50 };
        var sma = TechnicalIndicators.Sma(prices, 5);

        // SMA at index 4 should be average of all 5: (10+20+30+40+50)/5 = 30
        await Assert.That(sma[4]).IsEqualTo(30.0);
    }

    [Test]
    public async Task Sma_SlidingWindow_IsCorrect()
    {
        var prices = new double[] { 1, 2, 3, 4, 5, 6, 7 };
        var sma = TechnicalIndicators.Sma(prices, 3);

        // Index 2: (1+2+3)/3 = 2
        await Assert.That(sma[2]).IsEqualTo(2.0);
        // Index 3: (2+3+4)/3 = 3
        await Assert.That(sma[3]).IsEqualTo(3.0);
        // Index 6: (5+6+7)/3 = 6
        await Assert.That(sma[6]).IsEqualTo(6.0);
    }

    // ── EMA Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Ema_OutputLengthMatchesInput()
    {
        var prices = SamplePrices();
        var ema = TechnicalIndicators.Ema(prices, 12);
        await Assert.That(ema.Length).IsEqualTo(prices.Length);
    }

    [Test]
    public async Task Ema_SeedValue_IsSmaOfFirstPeriod()
    {
        var prices = new double[] { 10, 20, 30, 40, 50, 60 };
        var ema = TechnicalIndicators.Ema(prices, 3);

        // Seed at index 2: (10+20+30)/3 = 20
        await Assert.That(ema[2]).IsEqualTo(20.0);
    }

    [Test]
    public async Task Ema_WeightsRecentPricesMore()
    {
        // EMA should react faster to a price spike than SMA
        var prices = new double[] { 100, 100, 100, 100, 100, 200, 200, 200, 200, 200 };
        var ema = TechnicalIndicators.Ema(prices, 5);
        var sma = TechnicalIndicators.Sma(prices, 5);

        // After the spike, EMA should be higher than SMA at the same index
        // because it weights recent (higher) values more
        await Assert.That(ema[6]).IsGreaterThan(sma[6]);
    }

    // ── Bollinger Bands Tests ──────────────────────────────────────────

    [Test]
    public async Task BollingerBands_UpperAboveMiddleAboveLower()
    {
        var prices = SamplePrices();
        var (upper, middle, lower) = TechnicalIndicators.BollingerBands(prices, 20, 2.0);

        for (var i = 19; i < prices.Length; i++)
        {
            await Assert.That(upper[i]).IsGreaterThan(middle[i]);
            await Assert.That(middle[i]).IsGreaterThan(lower[i]);
        }
    }

    [Test]
    public async Task BollingerBands_ConstantPrices_BandsCollapse()
    {
        var prices = Enumerable.Repeat(100.0, 25).ToArray();
        var (upper, middle, lower) = TechnicalIndicators.BollingerBands(prices, 20, 2.0);

        // With no variance, upper == middle == lower == 100
        await Assert.That(upper[24]).IsEqualTo(100.0);
        await Assert.That(middle[24]).IsEqualTo(100.0);
        await Assert.That(lower[24]).IsEqualTo(100.0);
    }

    // ── RSI Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Rsi_OutputLengthMatchesInput()
    {
        var prices = SamplePrices();
        var rsi = TechnicalIndicators.Rsi(prices);
        await Assert.That(rsi.Length).IsEqualTo(prices.Length);
    }

    [Test]
    public async Task Rsi_ValuesAreBetween0And100()
    {
        var prices = SamplePrices();
        var rsi = TechnicalIndicators.Rsi(prices);

        for (var i = 0; i < rsi.Length; i++)
        {
            if (double.IsNaN(rsi[i])) continue;
            await Assert.That(rsi[i]).IsGreaterThanOrEqualTo(0);
            await Assert.That(rsi[i]).IsLessThanOrEqualTo(100);
        }
    }

    [Test]
    public async Task Rsi_StrongUptrend_Above50()
    {
        // Pure uptrend: each day higher than last
        var prices = new double[30];
        for (var i = 0; i < 30; i++) prices[i] = 100 + i * 10;

        var rsi = TechnicalIndicators.Rsi(prices);
        // RSI with only gains should be 100
        await Assert.That(rsi[14]).IsEqualTo(100);
    }

    // ── MACD Tests ─────────────────────────────────────────────────────

    [Test]
    public async Task Macd_OutputLengthMatchesInput()
    {
        var prices = SamplePrices(50);
        var (macd, signal, histogram) = TechnicalIndicators.Macd(prices);

        await Assert.That(macd.Length).IsEqualTo(prices.Length);
        await Assert.That(signal.Length).IsEqualTo(prices.Length);
        await Assert.That(histogram.Length).IsEqualTo(prices.Length);
    }

    [Test]
    public async Task Macd_HistogramIsMacdMinusSignal()
    {
        var prices = SamplePrices(50);
        var (macd, signal, histogram) = TechnicalIndicators.Macd(prices);

        for (var i = 0; i < prices.Length; i++)
        {
            if (double.IsNaN(histogram[i])) continue;
            var expected = macd[i] - signal[i];
            await Assert.That(Math.Abs(histogram[i] - expected)).IsLessThan(0.0001);
        }
    }

    // ── Stochastic Tests ───────────────────────────────────────────────

    [Test]
    public async Task Stochastic_KValuesBetween0And100()
    {
        var closes = SamplePrices();
        var highValues = SampleHighs();
        var lowValues = SampleLows();
        var (k, _) = TechnicalIndicators.Stochastic(highValues, lowValues, closes);

        for (var i = 0; i < k.Length; i++)
        {
            if (double.IsNaN(k[i])) continue;
            await Assert.That(k[i]).IsGreaterThanOrEqualTo(0);
            await Assert.That(k[i]).IsLessThanOrEqualTo(100);
        }
    }

    // ── ROC Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Roc_CorrectPercentageChange()
    {
        var prices = new double[] { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 150 };
        var roc = TechnicalIndicators.Roc(prices, 12);

        // Last value: (150 - 100) / 100 * 100 = 50%
        await Assert.That(roc[12]).IsEqualTo(50.0);
    }

    // ── CCI Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Cci_OutputLengthMatchesInput()
    {
        var closes = SamplePrices();
        var highValues = SampleHighs();
        var lowValues = SampleLows();
        var cci = TechnicalIndicators.Cci(highValues, lowValues, closes);

        await Assert.That(cci.Length).IsEqualTo(closes.Length);
    }

    // ── ADX Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Adx_ValuesBetween0And100()
    {
        var closes = SamplePrices();
        var highValues = SampleHighs();
        var lowValues = SampleLows();
        var (adx, plusDi, minusDi) = TechnicalIndicators.Adx(highValues, lowValues, closes);

        for (var i = 0; i < adx.Length; i++)
        {
            if (double.IsNaN(adx[i])) continue;
            await Assert.That(adx[i]).IsGreaterThanOrEqualTo(0);
            await Assert.That(adx[i]).IsLessThanOrEqualTo(100);
        }
    }

    // ── OBV Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Obv_OutputLengthMatchesInput()
    {
        var closes = SamplePrices();
        var vols = SampleVolumes();
        var obv = TechnicalIndicators.Obv(closes, vols);

        await Assert.That(obv.Length).IsEqualTo(closes.Length);
    }

    [Test]
    public async Task Obv_UpDay_AddsVolume()
    {
        var closes = new double[] { 100, 110, 105 };
        var vols = new double[] { 1000, 2000, 1500 };
        var obv = TechnicalIndicators.Obv(closes, vols);

        // Day 0: OBV = 1000
        // Day 1: close > prev close => OBV = 1000 + 2000 = 3000
        // Day 2: close < prev close => OBV = 3000 - 1500 = 1500
        await Assert.That(obv[0]).IsEqualTo(1000);
        await Assert.That(obv[1]).IsEqualTo(3000);
        await Assert.That(obv[2]).IsEqualTo(1500);
    }

    // ── VPT Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Vpt_OutputLengthMatchesInput()
    {
        var closes = SamplePrices();
        var vols = SampleVolumes();
        var vpt = TechnicalIndicators.Vpt(closes, vols);

        await Assert.That(vpt.Length).IsEqualTo(closes.Length);
    }

    // ── ATR Tests ──────────────────────────────────────────────────────

    [Test]
    public async Task Atr_OutputLengthMatchesInput()
    {
        var closes = SamplePrices();
        var highValues = SampleHighs();
        var lowValues = SampleLows();
        var atr = TechnicalIndicators.Atr(highValues, lowValues, closes);

        await Assert.That(atr.Length).IsEqualTo(closes.Length);
    }

    [Test]
    public async Task Atr_ConstantRange_EqualsRange()
    {
        // If H-L is always 10, ATR should converge to 10
        var closes = Enumerable.Repeat(100.0, 30).ToArray();
        var highValues = Enumerable.Repeat(105.0, 30).ToArray();
        var lowValues = Enumerable.Repeat(95.0, 30).ToArray();

        var atr = TechnicalIndicators.Atr(highValues, lowValues, closes);

        // After enough periods, ATR should be exactly 10
        await Assert.That(Math.Abs(atr[29] - 10.0)).IsLessThan(0.01);
    }

    // ── Bollinger Band Width Tests ─────────────────────────────────────

    [Test]
    public async Task BollingerBandWidth_ConstantPrices_IsZero()
    {
        var prices = Enumerable.Repeat(100.0, 25).ToArray();
        var bbw = TechnicalIndicators.BollingerBandWidth(prices, 20, 2.0);

        // No variance => width = 0%
        await Assert.That(bbw[24]).IsEqualTo(0.0);
    }

    // ── Historical Volatility Tests ────────────────────────────────────

    [Test]
    public async Task HistoricalVolatility_OutputLengthMatchesInput()
    {
        var prices = SamplePrices();
        var hv = TechnicalIndicators.HistoricalVolatility(prices);

        await Assert.That(hv.Length).IsEqualTo(prices.Length);
    }

    [Test]
    public async Task HistoricalVolatility_ConstantPrices_IsZero()
    {
        var prices = Enumerable.Repeat(100.0, 25).ToArray();
        var hv = TechnicalIndicators.HistoricalVolatility(prices);

        // Constant prices => log returns are all 0 => volatility = 0
        await Assert.That(hv[20]).IsEqualTo(0.0);
    }

    // ── ISK Velocity Tests ─────────────────────────────────────────────

    [Test]
    public async Task IskVelocity_IsProductOfAverageAndVolume()
    {
        var averages = new double[] { 100, 200, 300 };
        var vols = new double[] { 1000, 2000, 3000 };
        var iskVel = TechnicalIndicators.IskVelocity(averages, vols);

        await Assert.That(iskVel[0]).IsEqualTo(100_000);
        await Assert.That(iskVel[1]).IsEqualTo(400_000);
        await Assert.That(iskVel[2]).IsEqualTo(900_000);
    }

    // ── Parabolic SAR Tests ────────────────────────────────────────────

    [Test]
    public async Task ParabolicSar_OutputLengthMatchesInput()
    {
        var highValues = SampleHighs();
        var lowValues = SampleLows();
        var sar = TechnicalIndicators.ParabolicSar(highValues, lowValues);

        await Assert.That(sar.Length).IsEqualTo(highValues.Length);
    }

    // ── Donchian Channel Tests ─────────────────────────────────────────

    [Test]
    public async Task DonchianChannels_UpperIsHighestHigh()
    {
        var highs = new double[] { 10, 20, 15, 25, 30 };
        var lows = new double[] { 5, 10, 8, 12, 15 };
        var (upper, lower) = TechnicalIndicators.DonchianChannels(highs, lows, 3);

        // At index 2 (period 3): max of [10,20,15]=20, min of [5,10,8]=5
        await Assert.That(upper[2]).IsEqualTo(20);
        await Assert.That(lower[2]).IsEqualTo(5);

        // At index 4: max of [15,25,30]=30, min of [8,12,15]=8
        await Assert.That(upper[4]).IsEqualTo(30);
        await Assert.That(lower[4]).IsEqualTo(8);
    }

    // ── Edge Cases ─────────────────────────────────────────────────────

    [Test]
    public async Task Sma_EmptyInput_ReturnsEmpty()
    {
        var sma = TechnicalIndicators.Sma([], 5);
        await Assert.That(sma.Length).IsEqualTo(0);
    }

    [Test]
    public async Task Ema_EmptyInput_ReturnsEmpty()
    {
        var ema = TechnicalIndicators.Ema([], 5);
        await Assert.That(ema.Length).IsEqualTo(0);
    }

    [Test]
    public async Task Obv_EmptyInput_ReturnsEmpty()
    {
        var obv = TechnicalIndicators.Obv([], []);
        await Assert.That(obv.Length).IsEqualTo(0);
    }

    [Test]
    public async Task Rsi_InsufficientData_AllNaN()
    {
        var prices = new double[] { 100, 110, 105 }; // only 3 points, period 14
        var rsi = TechnicalIndicators.Rsi(prices);

        for (var i = 0; i < rsi.Length; i++)
            await Assert.That(double.IsNaN(rsi[i])).IsTrue();
    }
}
