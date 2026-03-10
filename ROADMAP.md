# EPIC — Phase 4 Roadmap

Features documented for future implementation.

## 4A. Blueprint Library
Full implementation with ESI character blueprints + SDE manufacturing data + build cost calculator.

## 4B. Industry Jobs View
Active/completed manufacturing/research jobs with progress bars.

## 4C. Wallet Transaction History
Journal entries with P/L summaries, filterable by type.

## 4D. Price History Charts
90-day price/volume charts using LiveCharts2.Avalonia, integrated into item summary panel.

## 4E. Market History / Daily Trade Volume
**ESI Endpoint:** `GET /markets/{region_id}/history/` — returns daily aggregates (volume traded, average price, highest, lowest, order count) per type for a region.

**Why:** Currently MDS (Market Day Supply) relies on user-entered daily consumption because we have no trade volume data. With historical daily volume we can auto-calculate MDS = `current_sell_volume / avg_daily_volume`, giving traders an at-a-glance measure of market liquidity and supply depth without manual input.

**Implementation notes:**
- Fetch and cache daily history per region/type (ESI cache timer: 23 hours).
- Store rolling averages (7-day, 30-day) in local DB for fast lookup.
- Update MDS columns in Market Compare to use avg daily volume when available, falling back to user-entered consumption if history is unavailable.
- Expose daily volume as its own grid column (e.g. "Avg Daily Vol").
- Can also feed into Price History Charts (4D) for the volume bars.
