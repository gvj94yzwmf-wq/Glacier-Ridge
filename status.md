# Glacier Ridge implementation status

Updated: 2026-12-16

## Releases

- **V1.2.1 — Camera fix (2026-12-16):** patch for V1.2. Removes the old scene camera that fought `OrbitCamera` on spawn, restores the camera settings it changed, and drops ski mode in below the top lift station. No simulation or save format changes.
- **V1.2 — Mountain analysis and map overlays (2026-12-15):** ranked bottlenecks, guest-flow/snow-surface/build-risk overlays, one live capacity value, board-upgrade visual sync and a working board snowmaking project, and overlay refresh fixes. No save format changes.

Full release notes for both versions are in `CHANGELOG.md`.

## Completed

- Closed-season days continue the calendar and weather while suspending daily operating bills and debt accrual.
- Day-speed catch-up is bounded to two simulation days per frame and retains remaining progress.
- Skier display objects are pooled, and repeated run-list work reuses a scratch buffer.
- Lift and snow-gun specifications use shared immutable definitions.
- Save slots use schema versioning, a simulation checksum, and safe legacy migration with readable load errors. Schema version 3 migrates older saves to the lift engineering model (re-signing the checksum and filling new lift detail from the legacy condition value).
- Stratton DEM coordinates are projected into local meters instead of stretched into a square, correcting the mountain's north-south proportions and summit alignment.
- Lift construction uses terrain-only placement raycasts, a locked confirmation preview, explicit geometry/research/funds checks, and visual-failure rollback. The preview now reports whether the proposed terminal connects to open runs; connected routes show the run count, while unserved routes receive an amber advisory and remain buildable.
- Camera navigation now includes Home to focus the base lodge and Tab to cycle open lifts, with framing based on each lift's span.
- A terrain-following dashed playable-boundary mesh appears while a build tool is active. It visualizes the existing build region without changing its bounds.
- New trail previews sample terrain pitch and show an average grade, steepest 30 m section, and Green Circle / Blue Square / Black Diamond rating. The measurements are stored on new runs and drive trail signage; old saves without those fields keep their existing labels.
- A toggleable lift-and-trail network overlay marks open lifts blue, served runs green, unserved runs amber, and closed runs grey; it refreshes when the resort simulation syncs.
- Lift engineering now models the whole drive line: per-class line speed, carrier spacing and counts, ride time, motor draw, wind limits, service intervals and tower spacing.
- Every lift tracks drive, grip, haul-rope, brake and foundation wear separately, with service clocks, unscheduled failures, emergency repairs, overhaul history and a maintenance log. Terrain-surveyed tower plans record span lengths, footing grades and ground clearance.
- Daily lift operations report riders carried, queues, average wait, uptime, downtime, trips, wind holds, power use and emergency repair costs per lift and for the whole fleet.
- New terrain-aware lift alignment checks tower spacing, maximum span, footing grades and midspan cable clearance before construction, and re-surveys lifts restored from saves.
- Lift hardware is now built per class: concrete footings, twin-leg towers with ladders, sheave trains, numbered plates and snow fences; span-sagged cable; terminal buildings with bullwheels, drive housings, glazing, sign gantries and a queue maze; distinct T-bar, double/quad chair and enclosed gondola cabin meshes.
- A full lift inspection card shows status, line geometry, capacity, ride time, queue and wait, uptime, power, service state, component wear bars, replacement costs, warnings, served trails and recent maintenance history. The fleet card summarises capacity, condition, service backlog and bottlenecks.

## Seven-chapter manual progress

- Chapter 1: partial. Day catch-up, pooling, shared lift/snow-gun definitions, and versioned saves are implemented. Fixed-rate simulation ticks, the full spatial hash, and a centralized command dispatcher are still outstanding.
- Chapter 2: partial. Placement includes terrain raycasts, confirmation, cost checks, and rollback; the preview explains open-trail connectivity and now surveys tower spans, footing grades and cable clearance. A full lift inspection card with per-component wear, service history and repair actions is implemented. Remaining: deeper build-risk and corridor-propagation analysis beyond the straight lift line.
- Chapter 3: partial. Home/Tab camera focus, the active-tool boundary, trail pitch grading, lift/trail network plus snowmaking overlays, ranked bottleneck analysis and the guest-flow, snow-surface and build-risk overlays are implemented. Remaining: deeper guest-flow and terrain build-risk analysis beyond trail-level data.
- Chapters 4–7: not yet completed.

## Verification

- EditMode suite: 46 of 46 pass in Unity 6000.6.4f1 (ResortSim, LiftEngineering, SnowSurface, ResortAnalysis).
- The Unity 6 project compiles in batch mode with 0 errors.
- A standalone V1.2 player probe at 1280x720, 1024x768 and 800x600 checked the Mountain Analysis card and the five overlays switched on and off, and captured the Build tab in screenshots. At 1280x720 it also checked the board new run and snowmaking projects and the coverage overlay rebuild on a day tick. All 112 checks passed with 0 exceptions, and the orbit camera moved 0.000 in every check.
- A standalone camera probe at 1280x720 checked the menu view, a new slot, ski mode and a continued slot: the legacy camera is gone, the orbit camera stayed still after a new slot (60 frames), after ski mode (30 frames) and after Continue (60 frames) with zero position and rotation change, ski mode started with over 3 units of terrain clearance and returned to the orbit view, and the player logged 0 exceptions.
- A headless 370-day simulation exercised lift construction, wear, breakdowns, overhaul, save/restore and legacy migration without exceptions.
- New scripts ship with their `.meta` files; no existing `.meta` file was edited.

## Next work

Proceed through Chapters 4–7, then finish the remaining Chapter 1–3 items (fixed-rate ticks, full spatial hash, command dispatcher, corridor-propagation build-risk analysis, deeper guest-flow analysis). Validate the release in the Unity editor. The full seven-chapter manual has not been completed.
