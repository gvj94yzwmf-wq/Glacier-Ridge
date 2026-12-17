# Glacier Ridge changelog

## Unreleased — Mini content update

Save schema moves to 8 for the new facility kind. Schema 7 (V1.3) saves load with their facilities and re-sign on the next save; older builds reject schema 8 saves instead of misreading the new building.

### New

- Seventh guest-service facility: Ice Rink. It needs a new Ice Rink research node in the Guest tree (after Alpine Spa), costs $340,000, adds $6.00 per guest, needs 4 staff and costs $780/day upkeep. It has its own base-area lot and an ice pad visual.
- Three new resort events join the rotation, now 10 events: Ice carnival (demand +16%, $5,200 sponsor income), Freestyle jam (demand +20%, $3,200 event cost) and Wellness weekend (demand +12%, $4,200 income). Each has a matching event advice line.
- Research tree expanded from 22 to 51 nodes in the same four branches: Mountain 13, Guest 14, Business 15 and Staff 9. New side lanes add Water Pumps, Snow Fences, Ice Crystal Lab, Automated Snow Plant, Lift Command Center, Ice Show Nights, Learn-to-Ski Program, Kids Snow Zone, Family Season Pass, Guest Loyalty Club, First Tracks Club, Village Shuttle, Asset Finance, Reserve Fund, Marketing Analytics, Viral Campaigns, Corporate Partners, Resort App, Membership Passes, Guest Data Platform, Global Event Series, Staff Training, Staff Housing, Operations Manager, Service Training, Staff Retention, Maintenance Crew, Safety Audit and Staff Benefits. Every node has a wired effect on snowmaking, melt, lift reliability or energy, guest service and spending, marketing, events, upkeep, cash yield, staffing, wages or satisfaction.

### Checks

- EditMode tests: 75 of 75 pass in Unity 6000.6.4f1, 0 compile errors.

## V1.3 — Seven-chapter update (2026-12-17)

Feature release after V1.2.1. The save format moves to schema 7. Existing V1.2.1 and schema 6 saves load as before and re-sign on the next save.

### New

- Fixed-rate simulation clock (`SimClock`, 0.05 s steps) with bounded catch-up of at most two days per frame. Day progress no longer depends on frame rate.
- Spatial hash index (`SpatialHashGrid`, `ResortSpatialIndex`) for served-run checks, snow-gun coverage, lift connection counts, lift inspection, run previews, network analysis and trail lists. It uses 64 m cells, deduplicates queries and handles negative coordinates.
- Single command dispatcher (`ResortCommandDispatcher`) for player actions. Commands validate state, return a uniform result with refresh flags, keep exact success and reject counts and write a 64-entry audit log. HUD actions, board decisions, season controls, facilities and build placement use it.
- Lift corridor survey: a 36 m swath with 13 cross-sections. `LiftCorridorModel` scores side slopes, cliff-size height jumps and gully dips, then propagates risk along the line. Corridor risk is stored on the lift, shown in the tower survey and access advisory, blended into the build-risk overlay and lift risk breakdown, and adds up to 25% to daily lift upkeep.
- Guest-flow model: `GuestFlowModel` routes daily visits by snow quality, surface, appeal and pitch fit. `FindFlowHotspots` ranks crowded trails and lift queue pressure with the number of lifts in reach. The guest-flow overlay uses the new pressure score, and bottlenecks report crowded trails and single-lift reliance.
- Six guest-service facilities: Base Restaurant, Rental Shop, Base Lodge, Terrain Park, Slope-side Hotel and Alpine Spa. Each needs its research, then adds a build cost, daily upkeep, staff requirement, revenue per guest and a village-edge building visual. The Resort tab lists all services; revenue and upkeep appear in the daily report and Finance tab; the Build tab opens each facility.
- Procedural audio: wind, lift hum and interface tick are generated at startup with no audio assets. The mix follows wind speed and open lifts. The Look & Feel sound toggle saves the preference.

### Changed and fixed

- Lift construction previews report the 36 m corridor survey and access advisory before confirmation.
- The resort audio component is reused across world rebuilds and recreates its sources, so slot starts and restores do not throw.
- Performance: `MeshKit.ToMesh` no longer subdivides flat-shaded procedural meshes to a minimum triangle count. Subdivision only multiplied triangles without adding shape detail. The Starter Stratton scene falls from 4,726,875 to 679,137 triangles; a quad chair drops from 66,816 to 1,044 triangles, and lift towers, stations, snow guns, ski gates and facilities shrink in the same way.
- Performance: forest meshes use fewer cone and trunk segments, tree snow crowns do not cast shadows, and tree candidate density follows the graphics preset (12,000 Performance, 18,000 High, 24,000 Ultra).
- Performance: daily seasonal snow blending uses `Color32` arrays and `SetPixels32` on a smaller blend texture (320 Performance, 512 High and Whistler, 768 Ultra). Two updates now take about 4.9 ms instead of 25.2 ms.
- Performance: lift animation caches terminal heights, hides chairs, cabins and seated passengers beyond camera range, reduces passenger fill, and turns off shadow casting for carriers and passengers. Full Whistler has 619 active mesh filters and 297 shadow casters instead of 3,519 and 3,461, with 1,996,615 triangles instead of 3,365,887. Full Stratton (14 runs, 8 lifts) has 1,373,678 triangles and 190 shadow casters.

### Removed for the Steam release

- Removed the player-controlled ski mode: the F shortcut, Player Skier object and `SkiPlayer.cs`, checkpoint gates, ski HUD overlays, the ski tutorial step, menu and briefing/loading/help promotions, the run selector, per-run ski records, and ski carve audio. Guest skier crowd, ski tracks and night skiing remain.

### Upgrade notes

- Save schema 7 removes the player-controlled ski mode and per-run ski records. Schema 6 saves keep their facilities and corridors and load without the removed fields. Schema 5 and older saves load with an empty facility list, zero corridor fields and no ski records, then re-sign on the next save.
- The product name and save location are unchanged from V1.2.1, so existing saves stay in place.
- New scripts ship with their `.meta` files; no existing `.meta` file was edited.

### Checks

- EditMode tests: 66 of 66 pass in Unity 6000.6.4f1, 0 compile errors.
- Added a checked-in schema 5 legacy save fixture and EditMode test (`Assets/Tests/SaveMigration/Editor/SaveMigrationTests.cs`). It loads an older trail and lift through the save migrations, checks empty facilities, zero corridor fields and no ski-record data, restores and ticks the resort, confirms the next save re-signs, and checks that a changed save fails the checksum.
- A pre-cleanup V1.3 player probe at 1280x720, 1024x768 and 800x600 checked facilities, procedural audio, guest-flow hotspots and overlay, the corridor survey and advisory, ski timer/gates/records/result and best readout, save schema 6 round-trip restore, and legacy schema 5 migration. All 219 checks passed with 0 failures and 0 exceptions (73 at each size). Its ski-mode checks predate the Steam cleanup and do not apply to this release.
- The pre-cleanup probe opened the Rental Shop and Base Restaurant through the command dispatcher, checked their staff, individual revenue and upkeep fields, scene objects, and saw day revenue of 14,204.02 against 720.00 upkeep. The Guest Flow overlay listed 2 hotspots. The corridor survey measured 36 m, and the stored lift width and risk matched the survey. Ski mode showed 3 gates, then saved a 42.5 s best time and 88 km/h top speed, led the status with the new-record note, and showed BEST 42.5 s on the overlay when the run was opened again. The schema 6 save restored 2 facilities, the ski record, the facility visual and 4 audio sources. A legacy schema 5 payload with an older trail and lift loaded, migrated to schema 6 with empty facilities and zero corridor and ski-record fields, restored and ticked, and re-signed on the next save.
- Pre-cleanup performance probe at 1280x720, High preset, vsync off: Starter idle 6.0–7.1 ms (142–167 fps) from 20.2 ms (49.5 fps), menu 5.8–6.8 ms from 10.8 ms, busy resort with 287 guests 7.6–9.3 ms (107–132 fps), ski mode 7.5–8.8 ms (114–133 fps) from 28.8 ms (34.8 fps), first day advance 7.6–10.5 ms, later day advances 2.1–9.2 ms across runs (2.1–2.6 ms in the final run), and two seasonal snow updates 3.4–5.1 ms from 25.2 ms. Full Stratton: idle 11.7 ms (86 fps), busy with 1,691 guests 13.9 ms (72 fps), ski mode 13.7 ms (73 fps). Full Whistler: idle 14.3–17.9 ms (56–70 fps), busy with 2,990 guests 16.7 ms (60 fps), ski mode 4.2–5.3 ms (189–240 fps). At 800x600: Starter idle 5.4 ms (185 fps), ski mode 7.6 ms (131 fps), Full Whistler idle 15.3 ms (65 fps). Facility smoke check: Rental Shop and Base Lodge both built through the command dispatcher; Starter idle with facilities and crowd was 7.8–10.0 ms (100–128 fps). Zero exceptions in all runs.
- The menu, tutorial and controls no longer list player skiing. The old F shortcut and ski overlay are gone.
- Not checked: manual mouse and keyboard input, real speaker output, and a fresh player build for this cleanup.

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
