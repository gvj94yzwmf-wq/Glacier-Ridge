# Glacier Ridge — alpine resort tycoon

A complete ski-resort management game built entirely in C# with no imported models, prefabs or scene
setup. Press play in `Assets/Scenes/SampleScene.unity` and the whole mountain, resort and HUD are
generated at runtime by `ResortGame` (`[RuntimeInitializeOnLoadMethod]`). The only art in the project
is the HUD skin under `Assets/Resources/Ui`; everything in the world is still built from code.

## What is in the game

**Mountain and world** (`Game/AlpineTerrain.cs`, `Game/ResortVisuals.cs`, `Graphics/*`)
- Analytic height field meshed at 560×560 across 2.4 km, with a 541 m summit, a groomed base pad,
  two secondary peaks and three layered distant ranges built from the same noise.
- The mountain carries one painted 1024² map (`Graphics/TerrainPaint.cs`): wind-packed snow on the
  ridges, strata-broken rock on anything steeper than about 40°, blue glacial ice in the shaded bowls,
  forest floor below the treeline and gravel around the village, with a tiling normal map for surface
  detail.
- 16,000 candidate tree spots resolve into spruce, fir, larch, saplings, dead snags, shrubs and
  frost-whitened trees above 300 m, with snow load that rises with altitude.
- 1,700 tilted boulders with snow caps, cliff ledge bands, fourteen icefalls with debris cones,
  avalanche fencing, a frozen lake with ice cracks, a summit hut with a cross and a hamlet down the
  valley whose windows light up at night.
- A live 24-hour clock drives a painted sky (`Graphics/AlpineSky.cs`): gradient dome, sun halo and
  bloom-bright core, a cratered moon that also lights the snow, 1,500 stars with a milky way, aurora
  ribbons, shooting stars and drifting cloud banks.
- URP post-processing (`Graphics/PostFx.cs`): ACES tonemapping, bloom, colour grading, white balance,
  vignette, grain, chromatic aberration, photo-mode depth of field and ski-speed motion blur, all
  graded by time of day and weather.
- Fan snow cannons line every piste with a visible spray plume; the plant is installed on day one and
  can be idled from the rail. A flag line marks the true summit.
- The base area is dressed with a marked car park, parked cars, a coach, a snowcat, a snowmobile,
  benches, ski racks, lamp posts that glow at dusk, fences, banners, gantry signage, a terrace with
  umbrellas and string lights, snowmen and ploughed snow.
- Wood smoke, exhaust, hot-tub steam, ground blizzard, ridge spindrift and a circling flock of birds
  keep the air moving; skiers leave powder trails.
- Snow sparkle drifts past the camera, lit pistes glow warm at night, and windows switch on across the
  village at dusk.
- Wind, lift hum and crowd ambience are synthesised at load time (`Game/ResortAudio.cs`) — the
  project still ships no audio assets.
- Six buildable facilities (restaurant, rental, lodge, terrain park, hotel, spa) appear on reserved pads
  around the base area with their own walls, roofs, lit windows and upkeep.
- Runs are draped ribbons with corduroy texture, marked edges, difficulty poles and a real lift line:
  towers, cables, moving chairs and top/bottom stations.

**Simulation** (`Sim/`)
- `ResortSim` runs one tick per day: demand, uphill capacity, ticket and ancillary revenue, payroll,
  lift upkeep, grooming, snowmaking, marketing, interest and principal. A new resort opens with the
  snow-cannon node owned and two winch cats, so day one holds cover through a warm spell.
- `LoanBook` models banks with individual APR, credit score, per-bank lending caps and emergency
  credit; interest accrues daily and payments amortise the principal.
- `StockMarket` simulates six tickers with weather- and sentiment-driven drift, news headlines,
  holdings, average cost and unrealised P/L.
- `TechTree` is 18 nodes across Mountain, Guest and Business branches. Unlocks are **bought once with
  cash and owned immediately** — there is no research timer. Snow Cannons is pre-owned at the start.
- `Facilities` are bought once each and earn per guest (restaurant, rental, lodge, terrain park, hotel,
  spa), each gated by its matching unlock, with their own upkeep and staffing requirement.
- Night skiing (the Night Skiing unlock) extends the lift day from 7 to 9 hours and lights the pistes.
- `WeatherSystem` drives clear/flurries/powder/overcast/rain/warm-spell/storm days, temperature,
  snow quality, snowfall totals and the fog and light look of the scene.
- A snow report tracks base depth, 24-hour snowfall and the season total; fresh snow builds the base and
  warm days melt it back.
- Roughly one day in six brings an event: a school group booking, a lift breakdown, storm damage (blunted
  by Avalanche Control), a warm wet night, a poached lifty or a photographer's visit.
- `SeasonGoals` tracks four targets (25k visits, $2.5M net worth, 82 reputation, four facilities).
- Lifetime guests/revenue and best-day records are kept for the season summary.
- `SaveCodec` (`Sim/SaveCodec.cs`) writes a versioned, tab-separated save of the entire season — runs,
  lifts, facilities and their levels, loans, stocks, weather and RNG state, goals and 40 days of history.
  Loading it and ticking both copies gives identical results (covered by a test).
- Every day autosaves; the game resumes the saved season on the next launch. Starting a new season wipes
  the save and rebuilds the resort in place.

**Interface** (`UI/ResortHudUgui.cs` and its two partials, `UI/UGuiKit.cs`, `UI/UiSkin.cs`) — a uGUI
widget tree built at runtime. One canvas carries a `CanvasScaler` set to 1920×1080 with
`matchWidthOrHeight` 0.5, so the interface scales with the window instead of reflowing into overlaps,
and a `HudSafeArea` component keeps it inside notches and rounded display corners. The top bar, the
icon rail, every panel row and all build/tile grids are real `HorizontalLayoutGroup`,
`VerticalLayoutGroup` and `GridLayoutGroup` trees sized with `LayoutElement`; each management tab is a
masked `ScrollRect` with a skinned scrollbar. `UGuiKit` supplies the nine-sliced art, the bar,
sparkline and minimap graphics, the tooltips and the built-in font, and every texture falls back to a
flat colour if the art is missing.

Widgets are constructed once and then refreshed in place (about seven times a second), so scroll
position, hover state and the tooltip survive the simulation ticking underneath; a tab only rebuilds
when its contents structurally change (a run is cut, a lift is scrapped, an unlock is bought).
The tabs: Resort (weather, snow report, goals, checklist, piste map with per-run grooming and
open/close, lifts with repair and scrap, facilities with upgrades, staff and ticket/marketing
sliders), Build (tiles for a run, all five lift types and six facilities), Finance (daily P&L line
items, a 30-day profit chart, capacity gauge, three banks with amount and term entry, and loan
repayment), Stocks (per-ticker sparklines with buy/sell/all actions) and Unlocks (branch cards of node
tiles with a detail card and one-click purchase). A KPI strip with the clock runs along the top bar and
Tab collapses the panel.

`UI/ResortHud.cs` is the original IMGUI interface, kept as a fallback. `ResortGame.CreateHud` builds it
when the `gr_hud_legacy` PlayerPref is set, `ResortHudUgui` calls `Game.UseFallbackHud()` if its widget
tree throws, and the settings panel has a HUD row that switches between the two and remembers the
choice. Both implement `IResortHud`, so gameplay code never knows which one is running.

**HUD extras** — a live minimap (runs, lifts, facilities and your camera focus), a 30-day profit bar
chart, a demand-versus-capacity gauge with a queue warning, a ticket-price demand estimate, run
popularity bars, a getting-started checklist, a season-goals card, a snow report card, stacking
colour-coded toasts, a build-cursor cost/validity readout, a pause menu with save / settings / new
season, an F1 controls-and-tips overlay, a settings panel (graphics quality, volume, shadows, snowfall,
sparkle) and a letterboxed photo mode. Every overlay scrolls with the mouse wheel, so nothing clips on
short screens.

**HUD art** (`Assets/Resources/Ui`) — 104 baked textures: 36 pictograms at 32 px and 16 px, and 32
nine-sliced pieces (panel, card, buttons, tabs, chips, icon buttons, text fields, tooltips, scrollbar
track and thumb, top bar, minimap frame, four toast palettes and the four research-node discs). They
are drawn at 16× by `Tools/make_ui_assets.py` and downsampled, so edges are anti-aliased and the icons carry a
top-lit bevel instead of being flat white. `UiSkin` loads them through `Resources` and returns null if
the folder is missing, in which case every style falls back to the flat colours and the old runtime
rasteriser, so deleting the art cannot break the HUD.

**Season flow** — a season summary appears when the 150 days end (or the bank takes over) with the
season's numbers, goal results and a restart button. Best ski times are saved per run and shown in the
ski overlay alongside the timer and a speed bar.

**Loading screen** (`UI/AlpineLoading.cs`) covers the world build with a gradient, a generated ridge
silhouette, a progress bar and rotating tips while `ResortGame` assembles the terrain over several
frames.

## Controls

| Input | Action |
| --- | --- |
| Right mouse drag | Orbit the camera |
| WASD / arrows | Pan the camera (Shift = 3× faster) |
| Left / middle drag | Pan the camera |
| Q / E | Rotate the camera |
| R | Reset the camera |
| Scroll | Zoom (about 20% per notch, from 45 m out to 2.6 km) |
| + / - (also PageUp / PageDown) | Zoom in and out without a wheel |
| Space | Pause |
| 1 / 2 / 3 / 4 (or 0) | 1×, 2×, 4×, paused |
| N | Advance one day |
| Tab | Show or hide the management panel |
| F3 | Cycle graphics preset (Low / Medium / High) |
| F2 | Cycle HUD density (Comfortable / Compact) |
| F4 | Toggle HUD high contrast |
| F | Ski a run yourself / return to management |
| Esc | Exit skiing, cancel a build tool, or open the pause menu |
| F1 | Controls and tips overlay |
| H | Photo mode (hides the whole HUD) |
| F5 | Save the season now |
| Skiing: A/D, W/Shift, S, Space | Turn, tuck, brake, jump |
| Skiing: R | Restart the run and the timer |

Build tools: press *Cut a new run* or a lift's *Place* button, then click two points on the mountain.
A run only earns money when a lift's top station is within 140 m of the run's top.

## HUD renderer

The uGUI HUD is the default. If it ever fails to build, or you want the old IMGUI overlay, the
settings panel switches renderers live and stores the choice in `PlayerPrefs`:

```
gr_hud_legacy = 0   uGUI panels (default)
gr_hud_legacy = 1   IMGUI overlay
```

## HUD motion

`UI/HudMotion.cs` holds four small components and two easing curves. Nothing here is a tweening
dependency; each animation is a coroutine on unscaled time, so the interface still moves while the
simulation is paused.

- **Panel slide-ins.** The icon rail and the management panel (`HudSlideIn`) fade in and travel 14 and
  26 units from their own edge. The resting `anchoredPosition` is captured on first enable and restored
  afterwards, so it never fights the anchors or the resolution scaling, and a panel hidden mid-slide
  is put straight back at rest.
- **Overlay entrances.** Every centred panel (`HudPanelIn`, attached inside `CenteredPanel`) fades in
  from 0.965 scale. That one line covers the pause menu, controls, settings, season summary and the
  first-run card, so no call site has to remember it.
- **Toast fades.** Toasts are pooled and were shown and hidden by toggling `SetActive`, which read as a
  flicker. `HudToastFader` fades a toast in over 0.16 s, and fades it out over 0.2 s before hiding it.
- **Button press feedback.** `HudPressPunch`, added by every button factory in `UGuiKit` and by the
  build tiles and preview cards, scales a button to 0.955 while held and springs back with an
  overshoot on release. Disabled buttons are skipped, because the event system still delivers pointer
  events to them even when `interactable` is false.

Scaling and alpha are used rather than size or position inside lists, so layout groups never see the
animation: a pressed tile shrinks in place without shoving its neighbours.

## HUD self-test

The screen-space HUD audits itself once, immediately after the widget tree is built, and says what it
found instead of failing quietly. One line reaches the Console:

```
[HUD] self-test passed: 412 widgets, 61 sprites resolved, Comfortable / Standard.
```

and the full report goes to `hud-selftest.log` next to `hud-error.log` in
`Application.persistentDataPath`. The report covers the canvas mode, sorting order, scale factor and
reference resolution; the screen size; counts of rects, graphics, labels, images, buttons, scroll
views, sliders, input fields, toggles and masks; the EventSystem and its input module; how many label
fonts resolved; how many untextured colour blocks there are; and the size and graphic count of the top
bar, icon rail, management panel, minimap, banner and tooltip.

It fails, with a `Debug.LogWarning` and a red status toast, on any of: no canvas or scaler, no
EventSystem or input module, no labels or buttons at all, labels with no font, a required region that
was never created, an active region with a zero size or no graphics, no baked art under
`Resources/Ui`, or any sprite name the HUD asked for and did not find. `UiSkin` records those misses
as they happen, so the list is exactly what this build requested rather than a hand-written guess.

Labels whose own height truncates them are counted separately, with up to six examples, because that
is the fastest way to see whether Compact density clips a two-line row. Hidden regions (the closed
panel, the build banner, the tooltip) are reported but not failed, since a hidden panel has no layout
to measure.

### Editor smoke test

`Assets/Editor/HudSmokeTest.cs` builds the HUD outside play mode and audits it, from **Tools → Alpine
Resort → Smoke test the uGUI HUD**, or headless:

```bash
Unity -batchmode -quit -projectPath . \
      -executeMethod HudSmokeTest.RunBatch -logFile "$(pwd)/Logs/hud-smoke.log"
```

which exits non-zero when anything is wrong. It builds the HUD twice, Comfortable and Compact, because
the metrics, padding and type all change with density, and checks that the canvas is screen-space
overlay with a `GraphicRaycaster` and a screen-size scaler; that an EventSystem with an input module
exists; that no sprite name the build asked for is missing from `Resources/Ui`; that no image uses a
sprite whose texture is gone; that every icon button resolved its glyph art; that every button has a
target graphic; and that the management panel, icon rail and top bar measure their `HudStyle` metrics.

The panel starts closed, which is why the runtime self-test cannot measure it: the smoke test opens it
for the measurement and closes it again. The HUD's own findings are folded into the report, so one
command covers both layers.

Outside play mode nothing has run `Awake`, so the test seeds a `ResortSim` and `Ready` itself and
states the style statics explicitly rather than inheriting whatever the last play session left. The
HUD's `OnDestroy` disposes its canvas and EventSystem with `DestroyImmediate` when the application is
not playing, so the test does not leave editor errors behind.

## HUD density and contrast

Press **F2** to cycle density and **F4** to toggle contrast from anywhere in the game; both are also
rows in the pause menu and in Settings → Interface, and both are remembered between sessions.

- **Density: Comfortable / Compact.** Compact sets type to 88% and tightens row heights, card padding,
  the icon rail, the top bar, build tiles, toasts, the minimap and the panel itself (380 → 338 units),
  so the whole management column sits in less screen. Panel width, bar height and rail width are read
  from `HudStyle`, so nothing overlaps when it shrinks.
- **Contrast: Standard / High contrast.** High contrast brightens every label step (body, dim and fine
  print), gives text a hard drop shadow, darkens all neutral panel, chip, button and toast chrome by
  45%, and keeps the amber accents and state colours untouched so colour still carries meaning. It is
  intended for the middle of the day, when a sunlit snowfield behind a translucent panel washes the
  interface out.

On the uGUI HUD both options rebuild the widget tree in place through
`ResortHudUgui.RebuildForStyle()`; the open tab and panel state survive. The IMGUI fallback reads the
same values: compact shrinks its type and narrows the top bar, rail and panel, and high contrast
brightens every text step and darkens the top bar, rail and panel backdrops.

```
gr_hud_compact  = 1   compact
gr_hud_contrast = 0   standard (default)
gr_hud_contrast = 1   high contrast
```

### First-run prompt

On a first visit the HUD opens a single **Set up your HUD** card with both choices as segmented
buttons, before the first day runs. It pauses the day, previews itself — every press rebuilds the HUD
at the new style, so the panel behind the card is the real interface, not a mock-up — and writes
`gr_hud_style_prompt = 1` as soon as it appears, so it never returns. Esc, the close button or
*Looks good* dismisses it and unpauses. It waits 1.2 s after the loading fade so it never lands on top
of the loading screen, and while it is open Tab and the pause button are ignored so nothing opens
underneath it.

Only the uGUI HUD shows the card; the IMGUI fallback keeps both options as rows in its pause menu.

### Preview in settings

Settings → Interface carries a **PREVIEW** block: four sample cards - Comfortable and Compact, each in
Standard and High contrast - so a mode can be seen before it is chosen. Each card is built at its own
density and contrast while `HudStyle`'s palette and metric statics are held at that mode for the
duration of the build and then restored in a `finally`; nothing is saved and no rebuild is requested,
so a sample cannot leak into the live HUD. Each card shows a title, a secondary line and an amber
rule, which is enough to read the type size, the secondary colour and the accent. Clicking a sample
applies that combination in a single rebuild.

One caveat: if the automatic sunlight boost is engaged, a Standard sample still applies your stored
Standard preference but the live HUD stays high-contrast until the glare eases. The contrast row reads
`High contrast (sunlight)` whenever that is why.

### Auto contrast in sunlight

`HudAutoContrast` watches the camera and raises the palette by itself while the view is full of sunlit
snow, then lowers it again once the glare eases. It is on by default, and Settings → Interface and the
pause menu both carry an **Auto contrast in sunlight** row stored as `gr_hud_auto_contrast` (0/1).
The player's own contrast choice is never touched: the boost is a separate runtime flag, and the label
reads `High contrast (sunlight)` while it is the sun that turned it on rather than the player.

The score is `sunlight × snow cover × (1 + 0.18 × glare) / 1.18`, built only from data the game
already has - the same sunrise and sunset curve as the lighting, a per-weather transmission (clear
1.0, warm spell 0.92, flurries 0.78, overcast 0.55, powder 0.5, rain 0.36, storm 0.3), the fraction of
the frame below the horizon (`0.5 + pitch / fov`, which on this map is snowfield), a five-sample
terrain check so a shot over the ridge into empty sky is discounted, and the dot product with the
direction of the sun. Nothing is read back from the GPU, so there is no `RenderTexture` stall and no
second scene render.

It engages at 0.62 after 0.9 s and releases at 0.42 after 2.5 s, with an 8 s cooldown, because a
palette change rebuilds the widget tree. On a clear day the default view scores 0.82, a horizon shot
0.52, overcast midday 0.47, dusk 0.36 and night 0.00, so it cannot flicker between them frame to frame.

## Graphics

`GRAPHICS.md` lists every implemented visual change with a number, grouped by system. All geometry,
textures and materials are generated at runtime; no art assets or extra packages were added.

### Visual toggles

Settings carries the graphics preset and the switches for the effects the overhaul added, under
**POST-PROCESSING** (bloom, film grain, chromatic aberration and the photo-mode depth of field) and
**SKY AND SCENERY** (the painted sky, and smoke, steam, blizzard, spindrift and birds).

Each switch is a gate on top of the preset, not a replacement for it: bloom turned on at the Low
preset still draws no bloom. The row says so - `Bloom: on - this preset turns it off` - because it
reads the pass's real state (`PostFx.BloomActive`) rather than assuming which preset disables what, so
a change to the preset's rules cannot leave the label lying.

Turning the painted sky off hides the dome, the clouds, the aurora and the sun and moon discs, and
falls back to the procedural skybox the game used before the overhaul. The sun keeps tracking the
clock while it is off, because the light is driven by the game rather than by the sky object. The
scenery switch does the same for the detail particles and the birds: the component stops, and its
own state is preserved, so turning it back on restores exactly what was there.

```
gr_bloom      = 1   bloom
gr_grain      = 1   film grain
gr_aberration = 1   chromatic aberration
gr_dof        = 1   depth of field, photo mode only
gr_sky        = 1   painted sky dome, clouds, aurora, sun and moon discs
gr_detail     = 1   scenery effects: smoke, steam, blizzard, spindrift, birds
```

## Tests

`Assets/Tests/EditMode/ResortSimTests.cs` covers the economic core (21 tests): run and lift
validation, grooming, lift capacity, loan interest and repayment, bankruptcy, stock trading, money-only
tech unlocks, facility gating, upgrades and revenue, night-skiing capacity, season goals, the save
round trip (including deterministic continuation after a reload) and the difficulty curve.

```bash
Unity -batchmode -quit -projectPath . -runTests -testPlatform EditMode \
      -testResults "$(pwd)/test-results.xml" -logFile "$(pwd)/Logs/test-run.log"
```

## Offscreen captures

`Assets/Editor/OffscreenCapture.cs` renders the resort with no window and no editor UI, so the
mountain and the interface can be looked at from a terminal or on a build machine:

```bash
Unity -batchmode -projectPath . \
      -executeMethod OffscreenCapture.RunBatch \
      -captureSize 1920x1080 \
      -captureOut "$(pwd)/Captures" \
      -logFile "$(pwd)/Logs/capture.log"
```

```
Captures/hud.png       the management panel open over the mountain
Captures/terrain.png   the same framing with the interface hidden
```

It exits 0 when both stills are written, and 1 with the reason when one is not - the resort not
loading, the HUD falling back to IMGUI, or a render texture the driver would not create. `-captureOut`
defaults to `Captures/` and is ignored by git; `-captureSize` defaults to 1920x1080 and is clamped to
between 320x240 and 8192x8192.

Two things about the command line are not obvious. There is deliberately no `-quit`: the process has
to stay alive long enough to enter play mode, and it ends itself once the stills are on disk (the tool
warns if it sees `-quit`). And `-nographics` will not work at all - the pixels have to be rasterised,
so the capture needs the GPU even though nothing is ever presented.

How it gets an image without a window: it opens the first enabled scene in the build settings, enters
play mode, waits for `ResortGame.Ready`, points the game camera at a `RenderTexture`, renders two
frames so the sky, snow and shadows have caught up, then reads the texture back and encodes a PNG.

The HUD is the awkward half. A screen-space overlay canvas is composited by the windowing system and
never passes through a camera, so for that shot the canvas is temporarily switched to
`RenderMode.ScreenSpaceCamera` and pointed at a second camera that renders the UI layer only, clearing
depth and nothing else. That camera has post-processing off on purpose: an overlay canvas is drawn
after the colour grade, so a HUD pulled through bloom and tonemapping would be a HUD the game never
shows. The panel is opened the way a player opens it, by pressing the first rail tab, and the shot is
taken after the 0.24 s slide-in so it is a still of the interface rather than a still of the animation.

The interface still has to exist as uGUI, so the capture sets `gr_hud_legacy` to 0 for its run and
puts the player's value back afterwards. It skips the one-time **Set up your HUD** card the same way:
that card lands 1.2 s after the resort opens, halfway through the shot, and showing it marks it as
seen - so a capture on a fresh machine would otherwise swallow the player's first visit. Both values
are restored when the process exits. If the uGUI tree fails to build and falls back to the IMGUI
overlay, the HUD shot fails and says so, because IMGUI paints straight to the window and no camera
sees it.

The sample scene still carries the pre-overhaul `AlpineTycoon` camera, which writes the main camera's
transform every frame. Script order against `OrbitCamera` is not defined, so the capture disables it
for the run and logs that it did; otherwise the framing of a still would depend on execution order.
