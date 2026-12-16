# Glacier Ridge implementation status

Updated: 2026-12-16

## Releases

- **V1.2.1 — Camera fix (2026-12-16):** patch for V1.2. Removes the old scene camera that fought `OrbitCamera` on spawn, restores the camera settings it changed, and drops ski mode in below the top lift station. No simulation or save format changes.
- **V1.2 — Mountain analysis and map overlays (2026-12-15):** ranked bottlenecks, guest-flow/snow-surface/build-risk overlays, one live capacity value, board-upgrade visual sync and a working board snowmaking project, and overlay refresh fixes. No save format changes.

Full release notes for both versions are in `CHANGELOG.md`.

## Completed

- Closed-season days continue the calendar and weather while suspending daily operating bills and debt accrual.
- Day-speed catch-up is bounded to two simulation days per frame and retains remaining progress.
- The day cycle now runs on a fixed-rate clock (`SimClock`, 0.05 s steps). Frame time is spent in equal steps, so day progress does not depend on frame rate, and catch-up stays bounded.
- Skier display objects are pooled, and repeated run-list work reuses a scratch buffer.
- Lift and snow-gun specifications use shared immutable definitions.
- Save slots use schema versioning, a simulation checksum, and safe legacy migration with readable load errors. Schema version 3 migrates older saves to the lift engineering model (re-signing the checksum and filling new lift detail from the legacy condition value).
- Save schema version 6 adds guest-service facilities, lift corridor survey fields and per-run ski records. Older saves load with empty facility lists and zero ski records, then re-sign on the next save.
- Stratton DEM coordinates are projected into local meters instead of stretched into a square, correcting the mountain's north-south proportions and summit alignment.
- Lift construction uses terrain-only placement raycasts, a locked confirmation preview, explicit geometry/research/funds checks, and visual-failure rollback. The preview now reports whether the proposed terminal connects to open runs; connected routes show the run count, while unserved routes receive an amber advisory and remain buildable.
- Lift placement now surveys a 36 m corridor with 13 cross-sections, not only the centre line. A pure `LiftCorridorModel` scores side slopes, cliff-size height jumps and gully dips, then propagates risk along the corridor with decay. Corridor risk is stored on the lift, shown in the tower survey and access advisory, blended into the build-risk overlay and lift risk breakdown, and adds up to 25% to lift daily upkeep for retaining and footing work.
- Camera navigation now includes Home to focus the base lodge and Tab to cycle open lifts, with framing based on each lift's span.
- A terrain-following dashed playable-boundary mesh appears while a build tool is active. It visualizes the existing build region without changing its bounds.
- New trail previews sample terrain pitch and show an average grade, steepest 30 m section, and Green Circle / Blue Square / Black Diamond rating. The measurements are stored on new runs and drive trail signage; old saves without those fields keep their existing labels.
- Trail build risk now includes pitch volatility (steepest 30 m pitch against average pitch) beside steepness and snow cover.
- A toggleable lift-and-trail network overlay marks open lifts blue, served runs green, unserved runs amber, and closed runs grey; it refreshes when the resort simulation syncs.
- A full spatial index (`SpatialHashGrid` plus `ResortSpatialIndex`) replaces linear scans for served-run checks, snow-gun coverage, lift connection counts, lift inspection and served-trail lists, run previews, lift connection advisories and network analysis. It uses a 64 m cell grid, deduplicates stamped queries and supports negative coordinates.
- All player actions go through one command dispatcher (`ResortCommandDispatcher`). Commands validate state, return a uniform result with map/structure refresh flags, keep exact success/reject counts and write a 64-entry audit log. HUD actions, board decisions, season controls and build placement use it.
- Board snowmaking now snaps the funded fan gun to the nearest sampled point on the open trail the simulation says it covers, then to any open trail point that still passes the coverage check. Curved OSM layouts no longer place the gun on open snow when a valid visible point exists. The resort audio component is reused across world rebuilds and recreates its sources, so slot starts no longer throw a `NullReferenceException`.
- Lift engineering now models the whole drive line: per-class line speed, carrier spacing and counts, ride time, motor draw, wind limits, service intervals and tower spacing.
- Every lift tracks drive, grip, haul-rope, brake and foundation wear separately, with service clocks, unscheduled failures, emergency repairs, overhaul history and a maintenance log. Terrain-surveyed tower plans record span lengths, footing grades and ground clearance.
- Daily lift operations report riders carried, queues, average wait, uptime, downtime, trips, wind holds, power use and emergency repair costs per lift and for the whole fleet.
- New terrain-aware lift alignment checks tower spacing, maximum span, footing grades and midspan cable clearance before construction, and re-surveys lifts restored from saves.
- Lift hardware is now built per class: concrete footings, twin-leg towers with ladders, sheave trains, numbered plates and snow fences; span-sagged cables; terminal buildings with bullwheels, drive housings, glazing, sign gantries and a queue maze; distinct T-bar, double/quad chair and enclosed gondola cabin meshes.
- A full lift inspection card shows status, line geometry, capacity, ride time, queue and wait, uptime, power, service state, component wear bars, replacement costs, warnings, served trails, risk breakdown and recent maintenance history. The fleet card summarises capacity, condition, service backlog and bottlenecks.
- Guest-flow analysis now looks past single-trail visits: `GuestFlowModel` routes daily visits by snow quality, surface, appeal and pitch fit, while `FindFlowHotspots` combines traffic density, share of the busiest trail, queue pressure and how many open lifts reach a trail. The guest-flow overlay uses the new pressure score, and bottlenecks report crowded trails and single-lift reliance.
- Ski mode now has an elapsed timer, three visible checkpoint gates, and saved best time and top speed per run. Gates count in any order, so one missed gate does not block the rest. The ski overlay shows time, gates and best time, and the finish message reports time and gates and leads with the new-record note when a record falls.
- Six guest-service facilities can be opened after their research: Base Restaurant, Rental Shop, Base Lodge, Terrain Park, Slope-side Hotel and Alpine Spa. Each has a cost, daily upkeep, revenue per guest, staff requirement and distinct village-edge building visual. Revenue and upkeep appear in the daily report and Finance tab, and the Resort tab lists all services.
- Procedural audio generates wind, lift hum, ski carve and interface tick buffers with no audio assets. A Look & Feel toggle saves the sound preference, and the audio mix follows wind speed, open lifts and ski speed.
- Ski controls now list R to restart the run beside the existing A/D, W, S, Space and F controls.

## Seven-chapter manual progress

- Chapter 1: complete. Fixed-rate simulation ticks, the full spatial hash and the centralized command dispatcher are implemented.
- Chapter 2: complete. Tower surveys now include corridor-propagation build-risk analysis beyond the straight lift line.
- Chapter 3: complete. Guest-flow hotspots, flow routing, congestion and terrain build-risk volatility extend the analysis beyond trail-level data.
- Chapter 4: complete (assumed scope). Ski mode timer, checkpoint gates and saved run records. The manual chapter text was not present in the repository, so this scope was inferred from the project work.
- Chapter 5: complete (assumed scope). Placeable guest-service facilities tied to existing research, with revenue, upkeep, staff, visuals and UI. The manual chapter text was not present in the repository.
- Chapter 6: complete (assumed scope). Guest-flow network routing, hotspot analysis, overlay pressure and bottleneck reporting. The manual chapter text was not present in the repository.
- Chapter 7: complete (assumed scope). Procedural audio, sound preference, controls polish and verification. The manual chapter text was not present in the repository; release validation in the Unity editor is still a manual step.

## Verification

- EditMode suite: 66 of 66 pass in Unity 6000.6.4f1 (ResortSim, LiftEngineering, SnowSurface, ResortAnalysis, SimInfrastructure, CorridorAndFlow, FacilityAndAudio). This adds 20 tests for the clock, spatial index, commands, facilities, ski records, corridor risk, guest flow, build risk and procedural audio.
- The Unity 6 project compiles in batch mode with 0 errors.
- A fresh standalone V1.2 player probe at 1280x720, 1024x768 and 800x600 checked the Mountain Analysis card, the five overlays switched on and off, the Build tab screenshots, and camera stability. All 181 checks passed with 0 exceptions (67 at 1280x720, 57 at each smaller size), and the orbit camera moved 0.000 in every check. At all three sizes the board snowmaking project on Whistler Full Mountain placed the fan gun at `(187.19, -451.65)` on the Burnt Stew Trail visible ribbon (0.00 from the path centerline inside the 5.93 half-width), with the scene object present and the coverage overlay rebuilt on a day tick. At 1280x720 it also checked the board new run project.
- A standalone camera probe at 1280x720 checked the menu view, a new slot, ski mode and a continued slot: the legacy camera is gone, the orbit camera stayed still after a new slot (60 frames), after ski mode (30 frames) and after Continue (60 frames) with zero position and rotation change, ski mode started with over 3 units of terrain clearance and returned to the orbit view, and the player logged 0 exceptions.
- A standalone board snowmaking probe checked four layouts. On Whistler Full Mountain the fixed spot was 161.95 from the nearest open run line, outside the 68 m range; the fallback gun moved to `(187.19, -451.65)` on the Burnt Stew Trail visible ribbon (0.00 from the path, half-width 5.93), the scene object matched, and the player logged 0 exceptions. Whistler Starter, Stratton Full Mountain and Stratton Starter also placed the gun on a visible ribbon (0.00, 2.66 and 0.00 from the nearest path); Stratton Full used the fixed spot and stayed on Standard. The probe also confirmed the audio slot-start path no longer throws.
- A headless 370-day simulation exercised lift construction, wear, breakdowns, overhaul, save/restore and legacy migration without exceptions.
- New scripts ship with their `.meta` files; no existing `.meta` file was edited.
- Not checked this turn: the added facilities, ski timer, guest-flow UI and corridor advisory in a standalone player. The board snowmaking fallback and the audio slot-start path were checked in the player; the EditMode suite compiles the game code.

## Next work

Validate the completed seven chapters in the Unity editor: check the new facilities, ski timer and records, corridor advisory, guest-flow hotspot card and procedural audio in a player build. Confirm the Chapter 4–7 scope matches the full manual text if that text is supplied. The manual text files themselves are not stored in this repository.
