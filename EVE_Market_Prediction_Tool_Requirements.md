# EVE Online Market Prediction Tool — Implementation Requirements

## Project Overview

Build a market analysis and prediction platform for EVE Online that ingests data from the ESI (EVE Swagger Interface) API and presents traders with standard financial charts, technical indicators, and predictive signals. The tool should feel comparable to platforms like TradingView or Bloomberg Terminal, adapted for EVE Online's unique market structure.

---

## 1. Data Layer — ESI API Integration

### 1.1 Primary Endpoints (All Public, No Auth Required)

| Endpoint | Data Returned | Cache Timer | Purpose |
|----------|--------------|-------------|---------|
| `/markets/{region_id}/history/` | `date`, `average`, `highest`, `lowest`, `volume`, `order_count` | Daily (expires ~11:05 UTC) | Historical daily price data per item per region |
| `/markets/{region_id}/orders/` | Full order book: `order_id`, `price`, `is_buy_order`, `volume_remain`, `volume_total`, `location_id`, `duration`, `issued`, `min_volume`, `range`, `type_id` | 5 minutes | Live order book snapshots |
| `/markets/prices/` | `adjusted_price`, `average_price`, `type_id` for all items | Daily | Global price index |
| `/markets/{region_id}/types/` | List of `type_id` values with active orders | Daily | Market indexing — discover which items are traded in a region |
| `/markets/groups/` and `/markets/groups/{id}/` | Market group hierarchy, names, child type IDs | Daily | Item categorization and grouping |

### 1.2 Supplementary Endpoints (For Predictive Features)

| Endpoint | Purpose |
|----------|---------|
| `/killmails/{killmail_id}/{killmail_hash}/` | Ship destruction data — correlate with demand spikes |
| `/sovereignty/campaigns/` | Sovereignty contests — predict regional supply disruptions |
| `/wars/` and `/wars/{war_id}/` | Active wars — predict fleet doctrine demand |
| `/industry/systems/` | Industry cost indices — predict manufacturing output shifts |
| `/universe/types/{type_id}/` | Item metadata (name, description, group) |
| `/universe/regions/` and `/universe/regions/{region_id}/` | Region metadata |
| `/route/{origin}/{destination}/` | Jump count between systems — for hauling route profitability |

### 1.3 Key Region IDs for Major Trade Hubs

| Hub | Region | Region ID |
|-----|--------|-----------|
| Jita | The Forge | 10000002 |
| Amarr | Domain | 10000043 |
| Dodixie | Sinq Laison | 10000032 |
| Rens | Heimatar | 10000030 |
| Hek | Metropolis | 10000042 |

### 1.4 Rate Limiting and Caching Rules

- ESI uses **error-based rate limiting**, not fixed request limits. Track the `X-ESI-Error-Limit-Remain` and `X-ESI-Error-Limit-Reset` response headers.
- Respect the `expires` response header — do not re-request before it lapses.
- Set a descriptive `User-Agent` header on all requests (e.g., `EVEMarketPredictor/1.0 contact@example.com`).
- Order book data pages contain up to 10,000 orders per page. Continue requesting pages until a page returns fewer than 10,000 results.
- The market history endpoint is rate limited to approximately 300 requests per minute (5/second).

### 1.5 Data Storage Requirements

- **Daily history**: Store all daily history records in a relational database (PostgreSQL recommended). Schema: `(type_id, region_id, date, average, highest, lowest, volume, order_count)`.
- **Order book snapshots**: Capture full order book snapshots at 5-minute intervals. Store in a time-series optimized format. Expect ~500MB/day compressed for all regions.
- **Derived fields**: Compute and store `open` (previous day's average), `close` (current day's average), and `spread` (lowest sell minus highest buy from order book) as derived columns.

---

## 2. Historical Data Sources

The ESI history endpoint only returns approximately one year of data. For deeper history required by prediction models, ingest from third-party archives.

### 2.1 EVE Ref (Primary Archive)

- **URL**: `https://data.everef.net/market-history/`
- **Coverage**: Daily market history going back to 2003 (EVE launch year)
- **Format**: Daily CSV archive files
- **Fields**: Same as ESI history — `date`, `average`, `highest`, `lowest`, `volume`, `order_count`, `type_id`, `region_id`
- **Update frequency**: Daily scrape after downtime, batched throughout the day
- **Import tool**: EVE Ref provides a Docker-based import command. Set `IMPORT_MARKET_HISTORY_MIN_DATE=2003-01-01` for full history, or omit for default (latest minus 450 days).
- **Note**: Archives may be updated in-place as new data is discovered. Track `totals.json` for record counts and re-import days with mismatches.

### 2.2 EveKit (Order Book Archive)

- **URL**: `https://storage.googleapis.com/evekit_md/YYYY/MM/DD/`
- **Coverage**: 2017–present (confirmed); daily history AND 5-minute order book snapshots
- **Format**: Gzip-compressed CSV in bulk files, indexed for random access
- **Order book snapshots**: 288 snapshots per day per type per region (every 5 minutes)
- **Size**: ~500MB/day for order book bulk files; ~90GB/year
- **Includes**: Inferred trade data (estimated individual trades derived from order book changes)

### 2.3 Other Sources

- **Adam4EVE** (`adam4eve.eu`): Operating since 2013. Provides separate buy/sell price tracking, margin analysis, and trade hub metrics. Has an API for historical data.
- **Fuzzwork** (`market.fuzzwork.co.uk`): Captures full order book every 30 minutes. Retains order-level data for 2 days. Provides aggregated market data API and CSV dumps.
- **Mokaam** (`mokaam.dk`): API combining ESI history with Adam4EVE data. Provides interpolation for missing days and pre-computed statistics.

### 2.4 Recommended Data Strategy

| Use Case | Recommended Source | Depth |
|----------|-------------------|-------|
| Active prediction models | ESI direct + self-collected snapshots | 1–3 years |
| Backtesting | EVE Ref archive | 2–5 years |
| Intraday analysis | EveKit order book archives OR self-collected | 6–12 months |
| Deep historical analysis | EVE Ref archive | 2003–present (use with caution — game mechanics change) |

---

## 3. Candlestick Chart Implementation

### 3.1 The Problem

The ESI market history endpoint does **not** provide Open or Close prices. A standard candlestick requires OHLC (Open, High, Low, Close). The ESI provides:

| Standard Field | ESI Field | Available |
|---------------|-----------|-----------|
| Open | — | **No** |
| High | `highest` | Yes |
| Low | `lowest` | Yes |
| Close | — | **No** |
| Volume | `volume` | Yes |

The `average` field is actually a **median** trade price (confirmed by community investigation), not a true mean. There is no opening bell or closing bell in EVE — the server runs 24/7 with a brief daily downtime.

### 3.2 Implementation Approaches (In Order of Preference)

**Approach A — Synthetic OHLC from daily history (Recommended starting point)**

- `Open` = previous day's `average`
- `High` = current day's `highest`
- `Low` = current day's `lowest`
- `Close` = current day's `average`
- `Volume` = current day's `volume`

This produces directional candle bodies (green if close > open, red if close < open) and supports standard candlestick pattern recognition (doji, engulfing, hammer, etc.). This approach requires only ESI history data.

**Approach B — True OHLC from order book snapshots**

- Collect 5-minute order book snapshots throughout the day
- `Open` = best ask price at first snapshot after downtime
- `Close` = best ask price at last snapshot before downtime
- `High` = maximum best ask across all daily snapshots
- `Low` = minimum best ask across all daily snapshots
- `Volume` = from daily history endpoint

This is the most accurate method but requires continuous order book collection or access to EveKit archives (2017+).

**Approach C — HLC bar chart fallback**

If neither synthetic OHLC nor order book data is available, render as High-Low-Close bars using `highest`, `lowest`, and `average`. Omit the candle body. This still supports trend lines, support/resistance, and most overlay indicators.

---

## 4. Technical Indicator Charts

All indicators below are computable from ESI data. Organize the UI so users can toggle indicators on/off and configure parameters.

### 4.1 Price Overlays (Drawn on the Price Chart)

| Indicator | Input Fields | Default Parameters | Description |
|-----------|-------------|-------------------|-------------|
| Simple Moving Average (SMA) | `average` | 7, 20, 50, 200 day periods | Smoothed price trend line. Crossovers signal trend changes. |
| Exponential Moving Average (EMA) | `average` | 9, 12, 26 day periods | Weighted toward recent prices, more responsive than SMA. |
| Bollinger Bands | `average` | 20-day SMA, 2 standard deviations | Upper/lower bands showing volatility envelope. Squeeze = impending breakout. |
| Parabolic SAR | `highest`, `lowest` | AF=0.02, max AF=0.20 | Trailing dots above/below price indicating trend direction. |
| Price Channels (Donchian) | `highest`, `lowest` | 20-day period | Highest high and lowest low over N days. Breakout boundaries. |

### 4.2 Momentum Oscillators (Separate Panel Below Price)

| Indicator | Input Fields | Default Parameters | Description |
|-----------|-------------|-------------------|-------------|
| Relative Strength Index (RSI) | `average` | 14-day period | 0–100 scale. >70 overbought, <30 oversold. |
| MACD | `average` | 12/26/9 (fast EMA / slow EMA / signal) | Trend + momentum. Buy when MACD crosses above signal line. |
| Stochastic Oscillator | `highest`, `lowest`, `average` | 14-day %K, 3-day %D | Compares close to range. >80 overbought, <20 oversold. |
| Rate of Change (ROC) | `average` | 12-day period | Percentage price change over N days. Momentum measure. |
| Commodity Channel Index (CCI) | `highest`, `lowest`, `average` | 20-day period | Uses typical price (H+L+C)/3. Identifies cyclical trends. |
| Average Directional Index (ADX) | `highest`, `lowest`, `average` | 14-day period | Measures trend strength (0–100). >25 = trending. |

### 4.3 Volume Charts

| Chart/Indicator | Input Fields | Description |
|----------------|-------------|-------------|
| Volume Bar Chart | `volume` | Daily trade volume as vertical bars. Color by price direction (green up, red down). |
| On-Balance Volume (OBV) | `volume`, `average` | Cumulative volume: add on up days, subtract on down days. Divergence from price signals reversals. |
| Volume-Price Trend (VPT) | `volume`, `average` | Like OBV but weights volume by percentage price change. |
| Order Count Chart | `order_count` | EVE-specific. Number of distinct orders filled. Compare to volume to detect large vs. small order activity. |
| ISK Velocity | `volume`, `average` | Computed as `average × volume`. Total ISK traded per day. Analogous to dollar volume. |

### 4.4 Volatility Charts

| Indicator | Input Fields | Default Parameters | Description |
|-----------|-------------|-------------------|-------------|
| Average True Range (ATR) | `highest`, `lowest`, `average` | 14-day period | Average daily price range. Use for stop-loss sizing and position sizing. |
| Bollinger Band Width | Derived from Bollinger Bands | 20-day | Percentage distance between upper and lower band. Narrow = consolidation. |
| Historical Volatility | `average` | 20-day rolling window | Standard deviation of daily log returns. |

### 4.5 EVE-Specific Charts (No Stock Market Equivalent)

| Chart | Data Source | Description |
|-------|------------|-------------|
| Bid-Ask Spread | `/markets/{region_id}/orders/` (collected over time) | Difference between lowest sell and highest buy order. Tracks market liquidity and station trading opportunity. |
| Market Depth | `/markets/{region_id}/orders/` (live) | Cumulative buy/sell volume at each price level. Shows support/resistance walls. |
| Inter-Hub Price Differential | History endpoint for multiple regions | Same item's price across Jita, Amarr, Dodixie, Rens, Hek. Visualizes arbitrage windows. |
| Destruction-to-Volume Ratio | Killmail data + market history | Ships/modules destroyed vs. market volume. Rising destruction with flat supply predicts price increases. |
| Regional Supply Heatmap | Orders endpoint across all regions | Geographic visualization of where supply is concentrated vs. scarce. |
| Fee-Adjusted Margin | Orders endpoint + tax/fee calculation | True profit margin after broker fees (base 3%) and sales tax (base 7.5%). Must account for skill-reduced rates. |

---

## 5. Prediction Engine Requirements

### 5.1 Minimum Data Requirements by Model Type

| Model | Minimum Data Points | Recommended | Notes |
|-------|-------------------|-------------|-------|
| ARIMA | 50 daily observations (~2 months) | 365–730 days (1–2 years) | Box & Jenkins classic recommendation is 50 minimum. Works best on stable, linear trends. |
| LSTM | 365 daily observations (~1 year) | 730–1,095 days (2–3 years) | Requires large datasets to avoid overfitting. Outperforms ARIMA on volatile, nonlinear data. |
| LSTM on 5-min snapshots | 1–3 months of snapshots | 6–12 months | ~105,000 data points per item per year. Excellent for intraday pattern detection. |
| Random Forest / XGBoost | 200+ daily observations | 1–2 years | Good for trend classification (up/down/flat). Less prone to overfitting than LSTM with small data. |
| Simple moving average crossover | 200 days (for 200-day SMA) | 1 year | Rule-based, not ML. Requires enough history to compute the longest MA used. |

### 5.2 Practical Data Depth Guidance

- **Do not use data older than 2–3 years for active prediction models.** EVE's economy undergoes major structural changes (tax reworks, citadel markets, scarcity eras, industry rebalances) that make old data reflect a fundamentally different market.
- **For backtesting**, using 3–5 years of data is appropriate to test strategy resilience across different market regimes.
- **Always validate stationarity** before applying ARIMA (use Augmented Dickey-Fuller test). Apply differencing if needed.
- **For LSTM**, scale data to [0,1] range using min-max normalization. Use a 70/30 or 80/20 train/test split. Use a lookback window of 10–30 days for daily data.

### 5.3 Feature Engineering Suggestions

Compute the following derived features from raw ESI data for model input:

- **Price features**: Daily return (%), log return, N-day momentum, distance from N-day high/low
- **Moving averages**: SMA and EMA at 7, 14, 20, 50 day windows
- **Volatility features**: ATR, Bollinger Band width, rolling standard deviation
- **Volume features**: Volume change (%), volume/order_count ratio (average order size), OBV
- **Spread features**: Bid-ask spread (from order book), spread as percentage of price
- **Cross-item features**: Price of related items (e.g., minerals that compose a manufactured item), price ratios between raw materials and finished goods
- **Event features**: Binary flags for patch days, expansion launches, known war declarations (from sovereignty/wars endpoints)

### 5.4 Prediction Targets

The system should support multiple prediction modes:

1. **Price direction** (classification): Will the price go up, down, or stay flat tomorrow/this week?
2. **Price level** (regression): What will the average price be tomorrow/this week?
3. **Volatility forecast**: Will the item's price become more or less volatile?
4. **Spread prediction**: Will the bid-ask spread widen or narrow?
5. **Anomaly detection**: Flag unusual volume or price movements that deviate from historical norms.

---

## 6. Architecture Recommendations

### 6.1 Data Pipeline

```
ESI API ──► Collector Service ──► Raw Data Store (PostgreSQL)
                                        │
                                        ▼
                                  Feature Engine ──► Feature Store
                                        │
                                        ▼
                                  Model Training ──► Model Registry
                                        │
                                        ▼
                                  Prediction API ──► Frontend Dashboard
```

### 6.2 Collection Schedule

| Data Type | Collection Frequency | Storage |
|-----------|---------------------|---------|
| Market history | Once daily after 08:00 UTC | Append to history table |
| Order book snapshots | Every 5 minutes | Time-series table, retain 6–12 months |
| Global prices | Once daily | Overwrite current prices table |
| Active market types | Once daily | Refresh types table |
| Killmails | Poll via zKillboard Redisq or websocket | Append to killmails table |
| Sovereignty campaigns | Every 30 minutes | Overwrite campaigns table |

### 6.3 Technology Stack Suggestions

- **Database**: PostgreSQL with TimescaleDB extension for time-series order book data
- **Data collection**: Python with `aiohttp` for async ESI requests, respecting cache timers
- **Feature computation**: Pandas / NumPy for indicator calculations
- **ML models**: scikit-learn for Random Forest/XGBoost; TensorFlow/Keras or PyTorch for LSTM
- **Charting frontend**: Lightweight Charts (TradingView open-source library), Recharts, or Plotly for interactive charts
- **API layer**: FastAPI or Flask serving predictions and chart data as JSON

---

## 7. Important Constraints and Caveats

### 7.1 EULA Compliance

- **Automated trading is not permitted.** The EVE Online game client is the only EULA-approved way to place buy/sell orders. This tool provides analysis and signals only — the human must execute all trades manually in-game.
- **Do not use ESI for structure/character discovery.** Abusing endpoints for discovery (e.g., scanning all structures or characters) can result in an ESI ban.

### 7.2 ESI Data Limitations

- **No individual trade data.** The ESI does not report individual trades. Trades must be inferred from order book changes (heuristic — canceled orders are indistinguishable from filled orders).
- **No Open/Close price.** The `average` field is actually a median. Synthetic OHLC must be derived (see Section 3.2).
- **No buy/sell breakdown in history.** The daily history aggregates buy and sell activity together. Separate buy/sell price tracking requires collecting and analyzing order book snapshots over time.
- **Structure market orders** are not included in the regional orders endpoint. They require authenticated access via `/markets/structures/{structure_id}/` with the `esi-markets.structure_markets.v1` scope.
- **History data may have gaps.** Some days may have missing data for low-volume items. Implement interpolation or forward-fill for missing days.

### 7.3 Market Structure Differences from Real Stock Markets

- **24/7 market** with brief daily downtime (~11:00 UTC). No opening/closing bell.
- **No short selling.** You cannot sell items you don't own.
- **Regional markets.** Each region has its own independent order book. Cross-region arbitrage requires physical hauling of goods.
- **Transaction fees**: Base broker fee is 3% (reducible with skills/standings). Base sales tax is 7.5% (reducible with Accounting skill to ~3.37% at max). A round-trip trade (buy + sell) costs approximately 5–8% in fees at minimum.
- **No market makers with special privileges.** All participants play by the same rules.
- **Player-driven supply.** All items are manufactured, looted, or mined by players. Supply shocks can be caused by wars, game patches, or organized player action.

---

## 8. MVP Feature Scope

For a minimum viable implementation, prioritize the following in order:

### Phase 1 — Data Foundation
- [ ] ESI history data collector for the 5 major trade hub regions
- [ ] Database schema and daily import pipeline
- [ ] EVE Ref archive import for 2+ years of backfill
- [ ] Order book snapshot collector running every 5 minutes

### Phase 2 — Core Charts
- [ ] Synthetic OHLC candlestick chart (Approach A from Section 3.2)
- [ ] Volume bar chart
- [ ] SMA/EMA overlays (configurable periods)
- [ ] Bollinger Bands
- [ ] RSI oscillator panel
- [ ] MACD oscillator panel

### Phase 3 — EVE-Specific Charts
- [ ] Bid-ask spread chart (from collected order book data)
- [ ] Market depth visualization
- [ ] Inter-hub price differential chart
- [ ] ISK velocity chart
- [ ] Order count chart

### Phase 4 — Prediction Engine
- [ ] Feature engineering pipeline
- [ ] ARIMA baseline model for price direction
- [ ] LSTM model for price level forecasting
- [ ] Anomaly detection for volume/price spikes
- [ ] Backtesting framework with historical data validation

### Phase 5 — Advanced Features
- [ ] Destruction-to-volume ratio (killmail integration)
- [ ] Cross-item correlation analysis (raw materials vs. manufactured goods)
- [ ] Patch day / expansion event impact analysis
- [ ] True OHLC from order book snapshots (Approach B from Section 3.2)
- [ ] Multi-item portfolio tracking and P&L calculation
- [ ] Alert system for prediction signals and anomaly detection

---

## 9. Reference Links

| Resource | URL |
|----------|-----|
| ESI API Explorer | `https://esi.evetech.net/ui/` |
| ESI Documentation | `https://docs.esi.evetech.net/` |
| EVE Developers Portal | `https://developers.eveonline.com` |
| EVE Ref Data Archive | `https://data.everef.net/` |
| EVE Ref Docs | `https://docs.everef.net/datasets/` |
| EveKit Market Data Docs | `https://evekit-documentation.readthedocs.io/en/latest/other/marketdata.html` |
| EveKit Archives (Google Storage) | `https://storage.googleapis.com/evekit_md/` |
| Fuzzwork Market Data | `https://market.fuzzwork.co.uk/` |
| Adam4EVE | `https://www.adam4eve.eu/` |
| Mokaam Historic Data API | `https://mokaam.dk/` |
| EVE Market Strategies Book (Open Source) | `https://orbitalenterprises.github.io/eve-market-strategies/index` |
| ESI Issues (GitHub) | `https://github.com/esi/esi-issues` |
