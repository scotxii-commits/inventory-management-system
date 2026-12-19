# Inventory Management System (C#)

> **Self-made demo / sample project** — built by me to demonstrate C#
> skills. It is not client work, and the sample data is invented.
>
> **Honesty note:** this code was written in an environment without a C#
> compiler (no dotnet/csc/mono available there), so it was **not compiled
> or run by me** before publishing. It targets .NET 8 and uses only the
> standard library; run the self-test below to verify on your machine.

Console inventory system for a small shop:

- Products with SKU, price, cost, stock, reorder level
- Stock in / sell operations with validation (overselling is rejected)
- Low-stock alerts
- JSON persistence (`System.Text.Json`) — save/load full state
- Sales & stock reports with LINQ: total units, retail/cost value,
  revenue, profit, top seller

## Run

```bash
dotnet run                 # demo scenario + report, writes inventory.json
dotnet run -- --self-test  # assertion tests (stock math, reports, JSON round-trip)
```

See `sample_inventory.json` (state after the demo scenario) and
`sample_output.txt` (expected demo output).

## Structure

- `Product`, `Sale`, `InventoryState` — data model (JSON-serializable)
- `InventoryService` — operations + LINQ reports + persistence
- `Program` — demo scenario and `--self-test` assertions

## Limitations

Single-user console demo: no database, no concurrency, no UI. Money uses
`decimal` to avoid floating-point rounding errors.
