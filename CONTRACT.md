# Sim ↔ client contract (v0, Phase 0)

The sim core (`src/IRGuild.Sim`) is driven only through this surface. Godot client, CLI, tests, bots
and future network code all use it. Changing it requires an ADR (`docs/decisions/`).

## Lifecycle
```csharp
var data = GameData.LoadFromDirectory("data/game");  // validates, resolves ids → indices
var sim  = new Simulation(data, seed: 42);
sim.Enqueue(new AdjustStockCommand(Tick: 24, City: "manchester", Good: "raw_cotton", Delta: 500));
sim.Step();                 // one tick = one month
sim.RunTicks(12);           // one year
WorldSnapshot s = sim.Snapshot();   // immutable copy; safe to keep across ticks
string h = sim.StateHash();         // SHA-256 of full state; equal hashes ⇔ identical worlds
```

## Commands (input)
- Abstract `SimCommand(long Tick)`; JSON-polymorphic on `"type"`.
- Applied at the start of `Tick`, before any system runs, in enqueue order. Commands for past ticks throw.
- Commands reference entities by **string id**, never by index (indices are an internal detail).
- v0 commands: `adjust_stock {tick, city, good, delta}` (debug/scenario).
- Lockstep multiplayer (Phase 1.5) = all peers exchange commands per tick and compare `StateHash()` periodically.

## Snapshot (output)
`WorldSnapshot { Tick, Year, Month, Cities[], PriceClampHits, UnmetDemandUnits, ShipmentsInTransit }`
`CitySnapshot { Id, Name, Population, Markets[] }`, `MarketSnapshot { Good, Stock, PriceFarthings }`.
Money is in farthings (4 per penny, 960 per pound). Display formatting (£ s d) is the client's job.

## Tick pipeline (order is part of the contract)
1. due commands → 2. (January) population growth + annual supply shocks → 3. shipment arrivals →
4. endowment output → 5. industries → 6. household consumption → 7. trade dispatch → 8. price formation → tick++
