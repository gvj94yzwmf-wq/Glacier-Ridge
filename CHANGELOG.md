# Glacier Ridge changelog

## V1.2.1 — Camera fix (2026-12-16)

Patch release for V1.2. No simulation or save format changes.

### Fixed

- The camera no longer glitches when a resort starts. The sample scene still held the old `AlpineTycoon` camera (`Alpine Tycoon Runtime`). It wrote the main camera every frame and fought `OrbitCamera` as soon as the resort view opened. The old object is removed from `SampleScene`. `ResortGame` still turns off a leftover copy at startup and restores the camera settings the old script changed (HDR, MSAA, clip planes, render target).
- Ski mode no longer starts behind the top lift station. The skier drops in just below the station, and the follow camera snaps to the new view instead of flying in from the resort camera.

### Upgrade notes

- The save format is unchanged (schema 5). Existing V1.2 saves load as before.
- If Unity asks to reload `SampleScene` after the update, accept it.
- The old `AlpineTycoon` scripts remain in the project, but the scene no longer uses them. `ResortGame` disables any leftover component at startup.

### Patch files

- Camera fix only: `Assets/Scenes/SampleScene.unity`, `Assets/Scripts/SkiResort/Game/SkiPlayer.cs`, `CHANGELOG.md`.
- Also holds V1.2 changes; the camera parts belong to V1.2.1: `Assets/Scripts/SkiResort/Game/ResortGame.cs` (the camera guard, `Start`, and camera settings in `BuildWorld`), `status.md`.

### Checks

- EditMode tests: 46 of 46 pass in Unity 6000.6.4f1, 0 compile errors.
- A standalone player probe at 1280x720 checked the menu, a new resort, ski mode and a continued resort. All ran with 0 exceptions. The legacy camera was not present. The orbit camera stayed still after a new slot, after ski mode and after Continue (0.000 position and rotation change during 60-, 30- and 60-frame checks). Ski mode kept over 3 units of terrain clearance.

## V1.2 — Mountain analysis and map overlays (2026-12-15)

Feature release. The save format is unchanged (schema 5).

### New

- Mountain Analysis card at the top of the Resort tab. It ranks the current bottlenecks with a severity and a recommended action: lift capacity and queues, wind holds, lift maintenance, trails without a lift, lifts that reach no trail, weak snow surface, staffing, and empty-mountain states (no lifts, lifts stopped, no trails, no skiable trail).
- Three new map overlays: guest flow (trail traffic and lift queue pressure), snow surface (powder, groomed, packed, ice) and build risk (steepness, thin cover, lift wear).
- One overlay at a time: Coverage, Network, Guest Flow, Snow Surface and Build Risk share the controls in the Mountain Analysis card, with a CLEAR button and a legend for the active layer.

### Changed

- The Mountain Analysis card shows live capacity (open lifts, staffing and board lift upgrades) as forecast guests, daily seats and used percent. The Operations card and the first-season briefing use the same value.
- The old CAPACITY CHECK card is removed. The new card shows live capacity at all times and raises a Lift capacity bottleneck when demand reaches 92% of seats.
- The Build tab keeps a Show/Hide Coverage Map button and its legend, so snowmaking coverage is still one click away while placing snow guns.

### Fixed

- Board-approved runs, lifts and snow cannons appear at once. Served state and the active overlay refresh when you accept a proposal.
- The board's snowmaking project now works on a new resort. Accepting "Install a snowmaking machine" unlocks Snowmaking and installs a fan gun. If the fixed board spot has no open trail in range, the machine goes at the middle of an open trail.
- Snowmaking coverage rebuilds on day ticks and season changes, like the network and analysis overlays.
- The active overlay redraws after grooming, open/close, scrapping, overhaul, stopping a lift and replacing a lift component.

### Checks

- EditMode tests: 46 of 46 pass. 11 new tests cover the bottleneck rules, overlay scores and live capacity; three new tests cover the board snowmaking project, its open-run fallback and the paid fan-gun research lock.
- A standalone player probe ran at 1280x720, 1024x768 and 800x600 with 0 exceptions. It checked the analysis bottlenecks and all five overlays toggled on and off with the camera stable (0.000 position and rotation change), and captured the Build tab in screenshots. At 1280x720 it also checked the board new run and snowmaking projects and the coverage overlay rebuild on a day tick. All 112 checks passed (40 at 1280x720, 36 at each smaller size).
