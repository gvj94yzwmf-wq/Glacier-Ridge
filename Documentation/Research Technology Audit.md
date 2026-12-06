# Glacier Ridge research audit

This audit maps each `TechTree` node to its runtime gate or simulation effect. Research is advanced by the daily simulation tick, ownership is serialized in `ResortSimState.UnlockedTech`, and the Research panel shows prerequisites, cost, duration, progress, and the node description.

“Checked” means the implementation path was inspected and the listed automated checks cover the relevant rule where available. It does not mean every economy balance or visual result has been play-tested individually.

| Technology | Prerequisite | Cost | Time | Unlock and effect | System / check |
|---|---|---:|---:|---|---|
| Snow Cannons (`snowmaking`) | None | $55,000 | 3 days | Enables the snowmaking toggle, fan-gun selector entry, construction, and weather-limited production. | Snowmaking gate in `TechTree.CanBuildSnowGun`, `ResortSim.CanPlaceSnowCannon`, and `ResortSim.Snowmaking`; unlock behavior covered by `SnowGunResearchUnlocksOnlyItsPromisedMachineTypes`. |
| Snow Lances (`snow_lances`) | Snow Cannons | $80,000 | 3 days | Enables the air-water lance and increases pile-spreading passes from two to three per groomer each day. | Selector and placement gate plus `SnowmakingSlotsPerGroomer`; unlock assertions in the snow-gun research test. |
| High-Pressure Fan Guns (`high_pressure_fans`) | Snow Cannons | $145,000 | 5 days | Fan guns produce 25% more snow and apply the stronger snow-quality recovery; their operation cost is 25% higher. | Fan branch in `ResortSim.Snowmaking`, `SnowmakingQualityGain`, and `SnowmakingCostMultiplier`; audited in source, not yet separately covered by an end-to-end weather test. |
| Grooming Fleet (`groomfleet`) | Snow Cannons | $85,000 | 4 days | Adds a second virtual winch-cat capacity: two more runs groomed per night and two additional required staff. | `TechTree.ExtraGroomers`, `ResortSim.GroomRuns`, snow-pile spreading, and `RequiredStaff`; code path audited. |
| Avalanche Control (`avalanche`) | Grooming Fleet | $120,000 | 5 days | Reduces storm-related melt on served pistes, helping preserve their operating snow depth. | `ResortSim.ApplyNaturalSnowfallAndMelt`; code path audited. |
| Night Skiing (`night`) | Avalanche Control | $190,000 | 6 days | Extends daily lift capacity calculation from 7 to 9 hours. | `ResortSim.Tick` capacity calculation; code path audited. |
| Express Detachables (`express`) | Night Skiing | $260,000 | 8 days | Unlocks high-speed quads and adds 18% throughput to open lifts. | `TechTree.CanBuildLift` and `LiftThroughputBonus`; code path audited. |
| Gondola Terminal (`gondola`) | Express Detachables | $340,000 | 9 days | Unlocks gondola construction. | `TechTree.CanBuildLift` and lift build UI; code path audited. |
| Ski School (`skischool`) | None | $45,000 | 2 days | Adds lesson-related ancillary revenue and improves beginner service. | `AncillaryPerGuest` and beginner service in `ResortSim`; code path audited. |
| Rental Shop (`rental`) | Ski School | $60,000 | 3 days | Adds rental ancillary revenue and improves family service. | `AncillaryPerGuest` and family service in `ResortSim`; code path audited. |
| Base Lodge Restaurant (`lodge`) | Rental Shop | $110,000 | 5 days | Adds food and beverage ancillary revenue. | `AncillaryPerGuest` in `ResortSim`; code path audited. |
| Terrain Park (`park`) | Base Lodge Restaurant | $130,000 | 5 days | Improves resort appeal and family service. | `AppealMultiplier`, family service, and daily reputation blend in `ResortSim`; code path audited. |
| Slope-side Hotel (`hotel`) | Terrain Park | $280,000 | 10 days | Adds lodging ancillary revenue and improves resort appeal. | `AncillaryPerGuest` and `AppealMultiplier`; code path audited. |
| Alpine Spa (`spa`) | Slope-side Hotel | $200,000 | 7 days | Adds spa ancillary revenue and improves resort appeal. | `AncillaryPerGuest` and `AppealMultiplier`; code path audited. |
| Marketing Department (`marketing`) | None | $40,000 | 2 days | Makes the existing marketing budget 45% more effective. | `MarketingEfficiency` in `ResortSim` demand calculation; code path audited. |
| Dynamic Pricing (`pricing`) | Marketing Department | $90,000 | 4 days | Changes the demand price-elasticity exponent from 0.85 to 0.62. | `Elasticity` in `ResortSim`; code path audited. |
| Treasury Office (`treasury`) | Dynamic Pricing | $140,000 | 6 days | Reduces new-loan APR by 1.25 percentage points and adds $250,000 to each lender’s borrowing limit. | Treasury-aware `RateFor`, `MaxBorrowFor`, and `TryBorrow`; `LoanPreviewBonusesMatchTreasuryResearch` verifies rate and limit changes. |
| Market Insight Desk (`insight`) | Treasury Office | $165,000 | 6 days | Adds a seven-day recent-trend note to each stock card; the note is an estimate, not a guaranteed forecast. Stock trading has no transaction fee before or after this unlock. | Stocks panel uses `Tech.StockInsight`; code path audited. |
| Brand Partnerships (`brand`) | Market Insight Desk | $210,000 | 7 days | Improves beginner and family service and multiplies reputation gains by 1.25. | Visitor-service and reputation calculations in `ResortSim`; code path audited. |
| Concierge Services (`concierge`) | Brand Partnerships | $240,000 | 8 days | Adds premium ancillary revenue and improves resort appeal. | `AncillaryPerGuest` and `AppealMultiplier`; code path audited. |

## Compatibility and validation notes

- Older saves with no `UnlockedTech` array restore with an empty research set. Existing save serialization already stores unlocked IDs and the current research ID/day count.
- Research duration advances through the normal daily tick; a completed node is added to the unlocked set once, and `CanStart` rejects owned nodes or missing prerequisites.
- The lift placement flow now uses the same straight terminal-to-terminal line for preview length and build cost, raycasts only against the terrain collider, requires the summit to be at least 25 m above the base, checks route bounds and research before confirmation, and refunds the cost if visual construction throws.
- The current guest-service technologies apply passive operational effects when researched. They do not yet create separate placeable rental, restaurant, hotel, or spa buildings; that remains a distinct construction feature rather than an implemented physical building system.
