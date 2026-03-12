using System;
using System.Collections.Generic;

namespace EveOnline.Industry.Helpers;

/// <summary>
/// Pure-math technical indicator calculations.
/// All methods return arrays aligned with the input arrays.
/// Values that cannot be computed (insufficient data) are <see cref="double.NaN"/>.
/// </summary>
public static class TechnicalIndicators
{
    // ── 4.1 Price Overlays ─────────────────────────────────────────────

    /// <summary>Simple Moving Average.</summary>
    public static double[] Sma(double[] values, int period)
    {
        var result = new double[values.Length];
        var sum = 0.0;

        for (var i = 0; i < values.Length; i++)
        {
            sum += values[i];
            if (i >= period)
                sum -= values[i - period];

            result[i] = i >= period - 1
                ? sum / period
                : double.NaN;
        }

        return result;
    }

    /// <summary>Exponential Moving Average.</summary>
    public static double[] Ema(double[] values, int period)
    {
        var result = new double[values.Length];
        var k = 2.0 / (period + 1);

        // Seed with SMA of first `period` values
        var seed = 0.0;
        for (var i = 0; i < values.Length; i++)
        {
            if (i < period - 1)
            {
                seed += values[i];
                result[i] = double.NaN;
            }
            else if (i == period - 1)
            {
                seed += values[i];
                result[i] = seed / period;
            }
            else
            {
                result[i] = values[i] * k + result[i - 1] * (1 - k);
            }
        }

        return result;
    }

    /// <summary>Bollinger Bands (upper, middle SMA, lower).</summary>
    public static (double[] Upper, double[] Middle, double[] Lower) BollingerBands(
        double[] values, int period = 20, double multiplier = 2.0)
    {
        var middle = Sma(values, period);
        var upper = new double[values.Length];
        var lower = new double[values.Length];

        for (var i = 0; i < values.Length; i++)
        {
            if (double.IsNaN(middle[i]))
            {
                upper[i] = double.NaN;
                lower[i] = double.NaN;
                continue;
            }

            var sumSq = 0.0;
            for (var j = i - period + 1; j <= i; j++)
            {
                var diff = values[j] - middle[i];
                sumSq += diff * diff;
            }

            var stdDev = Math.Sqrt(sumSq / period);
            upper[i] = middle[i] + multiplier * stdDev;
            lower[i] = middle[i] - multiplier * stdDev;
        }

        return (upper, middle, lower);
    }

    /// <summary>Parabolic SAR (Stop and Reverse).</summary>
    public static double[] ParabolicSar(double[] highs, double[] lows,
        double afStart = 0.02, double afMax = 0.20)
    {
        if (highs.Length < 2) return new double[highs.Length];

        var result = new double[highs.Length];
        var isLong = true;
        var af = afStart;
        var ep = highs[0]; // extreme point
        var sar = lows[0];

        result[0] = sar;

        for (var i = 1; i < highs.Length; i++)
        {
            var prevSar = sar;
            sar = prevSar + af * (ep - prevSar);

            if (isLong)
            {
                // SAR must not be above the two prior lows
                if (i >= 2) sar = Math.Min(sar, Math.Min(lows[i - 1], lows[i - 2]));
                else sar = Math.Min(sar, lows[i - 1]);

                if (lows[i] < sar)
                {
                    // Reverse to short
                    isLong = false;
                    sar = ep;
                    ep = lows[i];
                    af = afStart;
                }
                else
                {
                    if (highs[i] > ep)
                    {
                        ep = highs[i];
                        af = Math.Min(af + afStart, afMax);
                    }
                }
            }
            else
            {
                // SAR must not be below the two prior highs
                if (i >= 2) sar = Math.Max(sar, Math.Max(highs[i - 1], highs[i - 2]));
                else sar = Math.Max(sar, highs[i - 1]);

                if (highs[i] > sar)
                {
                    // Reverse to long
                    isLong = true;
                    sar = ep;
                    ep = highs[i];
                    af = afStart;
                }
                else
                {
                    if (lows[i] < ep)
                    {
                        ep = lows[i];
                        af = Math.Min(af + afStart, afMax);
                    }
                }
            }

            result[i] = sar;
        }

        return result;
    }

    /// <summary>Donchian Channels (highest high / lowest low over N days).</summary>
    public static (double[] Upper, double[] Lower) DonchianChannels(
        double[] highs, double[] lows, int period = 20)
    {
        var upper = new double[highs.Length];
        var lower = new double[highs.Length];

        for (var i = 0; i < highs.Length; i++)
        {
            if (i < period - 1)
            {
                upper[i] = double.NaN;
                lower[i] = double.NaN;
                continue;
            }

            var maxH = double.MinValue;
            var minL = double.MaxValue;
            for (var j = i - period + 1; j <= i; j++)
            {
                if (highs[j] > maxH) maxH = highs[j];
                if (lows[j] < minL) minL = lows[j];
            }

            upper[i] = maxH;
            lower[i] = minL;
        }

        return (upper, lower);
    }

    // ── 4.2 Momentum Oscillators ───────────────────────────────────────

    /// <summary>Relative Strength Index (0–100).</summary>
    public static double[] Rsi(double[] values, int period = 14)
    {
        var result = new double[values.Length];
        result[0] = double.NaN;

        if (values.Length <= period)
        {
            Array.Fill(result, double.NaN);
            return result;
        }

        // Calculate initial average gain/loss
        var gainSum = 0.0;
        var lossSum = 0.0;
        for (var i = 1; i <= period; i++)
        {
            var change = values[i] - values[i - 1];
            if (change > 0) gainSum += change;
            else lossSum += -change;
            result[i] = double.NaN;
        }

        var avgGain = gainSum / period;
        var avgLoss = lossSum / period;

        result[period] = avgLoss == 0 ? 100 : 100 - 100 / (1 + avgGain / avgLoss);

        // Smoothed RSI for remaining values
        for (var i = period + 1; i < values.Length; i++)
        {
            var change = values[i] - values[i - 1];
            var gain = change > 0 ? change : 0;
            var loss = change < 0 ? -change : 0;

            avgGain = (avgGain * (period - 1) + gain) / period;
            avgLoss = (avgLoss * (period - 1) + loss) / period;

            result[i] = avgLoss == 0 ? 100 : 100 - 100 / (1 + avgGain / avgLoss);
        }

        return result;
    }

    /// <summary>MACD line, Signal line, and Histogram.</summary>
    public static (double[] MacdLine, double[] Signal, double[] Histogram) Macd(
        double[] values, int fast = 12, int slow = 26, int signal = 9)
    {
        var fastEma = Ema(values, fast);
        var slowEma = Ema(values, slow);

        var macdLine = new double[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            macdLine[i] = double.IsNaN(fastEma[i]) || double.IsNaN(slowEma[i])
                ? double.NaN
                : fastEma[i] - slowEma[i];
        }

        // Build a contiguous array of valid MACD values for signal EMA
        var validStart = -1;
        for (var i = 0; i < macdLine.Length; i++)
        {
            if (!double.IsNaN(macdLine[i]))
            {
                validStart = i;
                break;
            }
        }

        var signalLine = new double[values.Length];
        var histogram = new double[values.Length];
        Array.Fill(signalLine, double.NaN);
        Array.Fill(histogram, double.NaN);

        if (validStart < 0) return (macdLine, signalLine, histogram);

        // Compute EMA of MACD line for signal
        var validMacd = new double[values.Length - validStart];
        Array.Copy(macdLine, validStart, validMacd, 0, validMacd.Length);

        var signalEma = Ema(validMacd, signal);
        for (var i = 0; i < signalEma.Length; i++)
        {
            signalLine[i + validStart] = signalEma[i];
            histogram[i + validStart] = double.IsNaN(signalEma[i])
                ? double.NaN
                : macdLine[i + validStart] - signalEma[i];
        }

        return (macdLine, signalLine, histogram);
    }

    /// <summary>Stochastic Oscillator (%K and %D).</summary>
    public static (double[] K, double[] D) Stochastic(
        double[] highs, double[] lows, double[] closes,
        int kPeriod = 14, int dPeriod = 3)
    {
        var k = new double[closes.Length];

        for (var i = 0; i < closes.Length; i++)
        {
            if (i < kPeriod - 1)
            {
                k[i] = double.NaN;
                continue;
            }

            var highestHigh = double.MinValue;
            var lowestLow = double.MaxValue;
            for (var j = i - kPeriod + 1; j <= i; j++)
            {
                if (highs[j] > highestHigh) highestHigh = highs[j];
                if (lows[j] < lowestLow) lowestLow = lows[j];
            }

            var range = highestHigh - lowestLow;
            k[i] = range == 0 ? 50 : (closes[i] - lowestLow) / range * 100;
        }

        // %D is SMA of %K
        var d = SmaOfNonNan(k, dPeriod);
        return (k, d);
    }

    /// <summary>Rate of Change (percentage).</summary>
    public static double[] Roc(double[] values, int period = 12)
    {
        var result = new double[values.Length];

        for (var i = 0; i < values.Length; i++)
        {
            if (i < period || values[i - period] == 0)
            {
                result[i] = double.NaN;
                continue;
            }

            result[i] = (values[i] - values[i - period]) / values[i - period] * 100;
        }

        return result;
    }

    /// <summary>Commodity Channel Index.</summary>
    public static double[] Cci(double[] highs, double[] lows, double[] closes, int period = 20)
    {
        var result = new double[closes.Length];

        // Typical price
        var tp = new double[closes.Length];
        for (var i = 0; i < closes.Length; i++)
            tp[i] = (highs[i] + lows[i] + closes[i]) / 3.0;

        for (var i = 0; i < closes.Length; i++)
        {
            if (i < period - 1)
            {
                result[i] = double.NaN;
                continue;
            }

            // SMA of typical price
            var sum = 0.0;
            for (var j = i - period + 1; j <= i; j++)
                sum += tp[j];
            var sma = sum / period;

            // Mean deviation
            var devSum = 0.0;
            for (var j = i - period + 1; j <= i; j++)
                devSum += Math.Abs(tp[j] - sma);
            var meanDev = devSum / period;

            result[i] = meanDev == 0 ? 0 : (tp[i] - sma) / (0.015 * meanDev);
        }

        return result;
    }

    /// <summary>Average Directional Index with +DI and -DI.</summary>
    public static (double[] Adx, double[] PlusDi, double[] MinusDi) Adx(
        double[] highs, double[] lows, double[] closes, int period = 14)
    {
        var len = closes.Length;
        var adx = new double[len];
        var plusDi = new double[len];
        var minusDi = new double[len];
        Array.Fill(adx, double.NaN);
        Array.Fill(plusDi, double.NaN);
        Array.Fill(minusDi, double.NaN);

        if (len < period + 1) return (adx, plusDi, minusDi);

        // True Range, +DM, -DM
        var tr = new double[len];
        var plusDm = new double[len];
        var minusDm = new double[len];

        for (var i = 1; i < len; i++)
        {
            tr[i] = Math.Max(highs[i] - lows[i],
                Math.Max(Math.Abs(highs[i] - closes[i - 1]),
                    Math.Abs(lows[i] - closes[i - 1])));

            var upMove = highs[i] - highs[i - 1];
            var downMove = lows[i - 1] - lows[i];

            plusDm[i] = upMove > downMove && upMove > 0 ? upMove : 0;
            minusDm[i] = downMove > upMove && downMove > 0 ? downMove : 0;
        }

        // Smoothed sums (Wilder's smoothing)
        var smoothTr = 0.0;
        var smoothPlusDm = 0.0;
        var smoothMinusDm = 0.0;

        for (var i = 1; i <= period; i++)
        {
            smoothTr += tr[i];
            smoothPlusDm += plusDm[i];
            smoothMinusDm += minusDm[i];
        }

        var dx = new double[len];
        Array.Fill(dx, double.NaN);

        for (var i = period; i < len; i++)
        {
            if (i > period)
            {
                smoothTr = smoothTr - smoothTr / period + tr[i];
                smoothPlusDm = smoothPlusDm - smoothPlusDm / period + plusDm[i];
                smoothMinusDm = smoothMinusDm - smoothMinusDm / period + minusDm[i];
            }

            if (smoothTr == 0)
            {
                plusDi[i] = 0;
                minusDi[i] = 0;
            }
            else
            {
                plusDi[i] = smoothPlusDm / smoothTr * 100;
                minusDi[i] = smoothMinusDm / smoothTr * 100;
            }

            var diSum = plusDi[i] + minusDi[i];
            dx[i] = diSum == 0 ? 0 : Math.Abs(plusDi[i] - minusDi[i]) / diSum * 100;
        }

        // ADX = smoothed average of DX
        var adxSum = 0.0;
        var adxStart = period + period - 1;
        if (adxStart >= len)
            return (adx, plusDi, minusDi);

        for (var i = period; i <= adxStart && i < len; i++)
            adxSum += (double.IsNaN(dx[i]) ? 0 : dx[i]);

        adx[adxStart] = adxSum / period;

        for (var i = adxStart + 1; i < len; i++)
        {
            adx[i] = (adx[i - 1] * (period - 1) + (double.IsNaN(dx[i]) ? 0 : dx[i])) / period;
        }

        return (adx, plusDi, minusDi);
    }

    // ── 4.3 Volume Indicators ──────────────────────────────────────────

    /// <summary>On-Balance Volume.</summary>
    public static double[] Obv(double[] closes, double[] volumes)
    {
        var result = new double[closes.Length];
        if (closes.Length == 0) return result;

        result[0] = volumes[0];
        for (var i = 1; i < closes.Length; i++)
        {
            if (closes[i] > closes[i - 1])
                result[i] = result[i - 1] + volumes[i];
            else if (closes[i] < closes[i - 1])
                result[i] = result[i - 1] - volumes[i];
            else
                result[i] = result[i - 1];
        }

        return result;
    }

    /// <summary>Volume-Price Trend.</summary>
    public static double[] Vpt(double[] closes, double[] volumes)
    {
        var result = new double[closes.Length];
        if (closes.Length == 0) return result;

        result[0] = 0;
        for (var i = 1; i < closes.Length; i++)
        {
            var pctChange = closes[i - 1] == 0 ? 0 : (closes[i] - closes[i - 1]) / closes[i - 1];
            result[i] = result[i - 1] + volumes[i] * pctChange;
        }

        return result;
    }

    /// <summary>ISK Velocity (average price x volume).</summary>
    public static double[] IskVelocity(double[] averages, double[] volumes)
    {
        var result = new double[averages.Length];
        for (var i = 0; i < averages.Length; i++)
            result[i] = averages[i] * volumes[i];
        return result;
    }

    // ── 4.4 Volatility Indicators ──────────────────────────────────────

    /// <summary>Average True Range.</summary>
    public static double[] Atr(double[] highs, double[] lows, double[] closes, int period = 14)
    {
        var result = new double[closes.Length];
        if (closes.Length == 0) return result;

        result[0] = highs[0] - lows[0];

        var trValues = new double[closes.Length];
        trValues[0] = result[0];

        for (var i = 1; i < closes.Length; i++)
        {
            trValues[i] = Math.Max(highs[i] - lows[i],
                Math.Max(Math.Abs(highs[i] - closes[i - 1]),
                    Math.Abs(lows[i] - closes[i - 1])));
        }

        // Wilder's smoothing
        var sum = 0.0;
        for (var i = 0; i < Math.Min(period, closes.Length); i++)
        {
            sum += trValues[i];
            result[i] = i < period - 1 ? double.NaN : sum / period;
        }

        for (var i = period; i < closes.Length; i++)
        {
            result[i] = (result[i - 1] * (period - 1) + trValues[i]) / period;
        }

        return result;
    }

    /// <summary>Bollinger Band Width (percentage).</summary>
    public static double[] BollingerBandWidth(double[] values, int period = 20, double multiplier = 2.0)
    {
        var (upper, middle, lower) = BollingerBands(values, period, multiplier);
        var result = new double[values.Length];

        for (var i = 0; i < values.Length; i++)
        {
            if (double.IsNaN(middle[i]) || middle[i] == 0)
            {
                result[i] = double.NaN;
                continue;
            }

            result[i] = (upper[i] - lower[i]) / middle[i] * 100;
        }

        return result;
    }

    /// <summary>Historical Volatility (annualized std dev of log returns).</summary>
    public static double[] HistoricalVolatility(double[] closes, int period = 20)
    {
        var result = new double[closes.Length];
        Array.Fill(result, double.NaN);

        if (closes.Length < period + 1) return result;

        var logReturns = new double[closes.Length];
        logReturns[0] = double.NaN;
        for (var i = 1; i < closes.Length; i++)
            logReturns[i] = closes[i - 1] > 0 ? Math.Log(closes[i] / closes[i - 1]) : 0;

        for (var i = period; i < closes.Length; i++)
        {
            var sum = 0.0;
            for (var j = i - period + 1; j <= i; j++)
                sum += logReturns[j];
            var mean = sum / period;

            var sumSq = 0.0;
            for (var j = i - period + 1; j <= i; j++)
            {
                var diff = logReturns[j] - mean;
                sumSq += diff * diff;
            }

            // Annualize: multiply by sqrt(365) for daily EVE data
            result[i] = Math.Sqrt(sumSq / (period - 1)) * Math.Sqrt(365) * 100;
        }

        return result;
    }

    // ── Helpers ─────────────────────────────────────────────────────────

    /// <summary>SMA that skips NaN leading values.</summary>
    private static double[] SmaOfNonNan(double[] values, int period)
    {
        var result = new double[values.Length];
        var count = 0;
        var sum = 0.0;

        for (var i = 0; i < values.Length; i++)
        {
            if (double.IsNaN(values[i]))
            {
                result[i] = double.NaN;
                continue;
            }

            count++;
            sum += values[i];

            if (count >= period)
            {
                if (count > period)
                {
                    // Find the value to subtract (go back `period` valid values)
                    var toRemove = FindNthValidBack(values, i, period);
                    sum -= toRemove;
                }

                result[i] = sum / period;
            }
            else
            {
                result[i] = double.NaN;
            }
        }

        return result;
    }

    private static double FindNthValidBack(double[] values, int currentIndex, int n)
    {
        var count = 0;
        for (var i = currentIndex; i >= 0; i--)
        {
            if (!double.IsNaN(values[i]))
            {
                count++;
                if (count == n + 1) return values[i];
            }
        }

        return 0;
    }
}
