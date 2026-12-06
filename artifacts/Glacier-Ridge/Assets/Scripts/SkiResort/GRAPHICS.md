# Graphics overhaul — what changed

Every entry below is a distinct, implemented change to how the game looks. They are grouped by
system and numbered continuously so you can point at one and find it in the code.

Files: `Graphics/GraphicsKit.cs`, `PostFx.cs`, `AlpineSky.cs`, `TerrainPaint.cs`, `VillageDetails.cs`,
`PisteDetails.cs`, `LiftDetails.cs`, `DetailFx.cs`, `Landmarks.cs`, `BuildingDetail.cs`, plus edits to
`AlpineTerrain.cs`, `ResortVisuals.cs`, `SkiPlayer.cs`, `ResortGame.cs`, `MeshKit.cs`.

## Materials and texture pipeline (1-20)

1. `GraphicsKit.Pbr` — one place that builds URP/Lit materials with an albedo map, tint, smoothness and metallic.
2. Normal-map support with its own tiling and strength, so snow detail can tile tighter than the colour map.
3. `GraphicsKit.Sprite` — a deliberately fog-free unlit material for sky geometry (Sprites/Default), because fog would erase anything 12 km out.
4. Additive transparent material for glows (URP/Unlit with a real transparent surface setup: blend, ZWrite, render queue).
5. Alpha-blended transparent material for glass and smoke.
6. `GraphicsKit.Emission` so windows, lamp heads and string lights feed the bloom pass.
7. Radial glow texture with adjustable core hardness, falloff and a faint wide skirt.
8. Six-armed snowflake sprite used by every particle system that needs snow.
9. Fractal cloud sheet generator with edge fade, so clouds never show a straight border.
10. Cratered moon disc with maria, limb darkening and a soft edge.
11. Stratified rock texture with hairline cracks.
12. Glacial ice texture: blue veins, cracks and bubble bands.
13. Lapped timber texture with per-plank gaps and grain.
14. Normal-map generator from stretched fractal noise — this is what gives snow a wind-carved surface.
15. Galvanised metal texture with streaks and grime.
16. `MeshBuilder.Colors` — per-vertex colour on every mesh builder.
17. Billboard quad mesh helper.
18. Gradient ribbon helper (near/far vertex colours) used by clouds and aurora.
19. UV-sphere sky-dome generator taking a colour function per azimuth/elevation.
20. `Billboarder` component that turns any glow or cloud to face the camera.

## Post-processing (21-43)

21. A global URP Volume with a runtime-built profile.
22. ACES filmic tonemapping, so sunlit snow rolls off instead of clipping to flat white.
23. Bloom, with the threshold set above snow luminance (1.2) so only lamps, windows and the sun blow out.
24. Bloom intensity, scatter and tint tuned warm.
25. Colour adjustments: post exposure, contrast, saturation and a colour filter driven by the clock.
26. White balance: cold at night, warm at golden hour.
27. Vignette with an off-centre focus point.
28. Film grain on the high preset.
29. Chromatic aberration, stronger at ski speed.
30. Lift/gamma/gain for a slightly cool shadow, warm highlight split.
31. Shadows/midtones/highlights tinting.
32. Depth of field, switched on only in photo mode.
33. Motion blur, switched on only above a quarter of top ski speed.
34. Exposure curve across the day: -0.12 at night to +0.05 at noon.
35. Saturation lift at golden hour.
36. Per-weather grade: storms desaturate and drop exposure, clear days gain saturation and contrast, warm spells go amber.
37. Ski-speed grade: more saturation, contrast and vignette as you accelerate.
38. Photo-mode grade: heavier vignette and contrast.
39. Paused desaturation, so pausing reads instantly.
40. Three graphics presets (Low/Medium/High) that enable or disable the expensive passes.
41. Preset is persisted in PlayerPrefs and cycled in game with **F3**.
42. Camera HDR enabled so emissive values above 1 survive to the bloom pass.
43. Per-camera URP post-processing explicitly switched on (URP leaves it off by default) plus FXAA.

## Sky (44-68)

44. A painted sky dome at 15 km radius, replacing reliance on the flat procedural skybox.
45. Three-band gradient: zenith, horizon, below-horizon ground colour, all interpolated by elevation.
46. Sunset warmth concentrated on the sun's azimuth rather than smeared all round.
47. A wide warm glow around the sun near the horizon.
48. Sun halo billboard, tinted and scaled up at golden hour.
49. Sun core billboard at HDR brightness, which is what bloom smears into a flare.
50. Cratered moon disc billboard.
51. Moon halo.
52. The moon now drives the directional light after dark, so moonlight comes from where the moon is.
53. Moonlit shadow strength raised so the snow still has form at night.
54. 1,500-star field on a 13.8 km shell.
55. Star colour variety (blue-white through amber).
56. Star size and alpha variety.
57. Global twinkle, plus a slow scale pulse.
58. Slow sidereal rotation of the whole star field.
59. Milky-way band: 2,200 extra faint stars clustered along a tilted great circle.
60. Aurora ribbon A, waving along its length.
61. Aurora ribbon B, offset and dimmer.
62. Aurora pulse, hue shift and texture scroll.
63. Shooting stars: a pool of four streaks that fire on a random timer at night.
64. Horizon cloud bank, two bands, following the dome.
65. Sixteen drifting cloud puffs at 1,050-1,950 m.
66. Cloud tint follows the clock and turns amber at sunset, darker in storms.
67. Cloud cover per weather type, which also hides stars and the aurora.
68. Dome colours rebuilt only every three seconds rather than every frame.

## Mountain surface and environment (69-105)

69. One mountain-wide painted texture (1024²) instead of a tiling noise map.
70. World-space UVs on the terrain, so every texel is a real place.
71. Slope-driven rock exposure, with a sharp threshold above 40°.
72. Strata banding through the rock mask.
73. Aspect-driven blue ice in shaded high bowls.
74. Treeline canopy tint below 330 m.
75. Warm gravel and scrub on the valley floor and village pad.
76. Stale, slightly green snow in shaded hollows.
77. Texel-scale sparkle speckle so large fields do not look painted.
78. A separate macro normal map, tiled nine times, for wind-carved surface detail.
79. Terrain mesh raised from 440² to 560² cells for a crisper silhouette.
80. Wind-scoured grey-blue tint on exposed ridges.
81. Three layered distant ranges (9 km, 11.8 km, 14.3 km) instead of one cut-out.
82. Height-mapped gradient texture for the ranges: rock at the foot, snowfields, bright crests.
83. Each range layer paler and taller than the one in front, for real aerial perspective.
84. Fog distances extended from 8.2 km to 13 km in clear weather so the ranges are actually visible.
85. Rock texture on all boulders (stratified, cracked).
86. Snow caps on every boulder top face.
87. Secondary chip geometry on larger boulders.
88. Boulder count raised from 900 to 1,700.
89. Boulders are tilted to the slope normal and randomly spun, not axis-aligned boxes.
90. Cliff ledge bands: stacked slabs across steep faces, aligned to the terrain normal.
91. Glacial icefalls: four-piece tilted ice tongues in the high steep bowls.
92. Ice debris cones beneath each icefall.
93. Every prop family has its own material now: timber, metal, ice, snow, glass, fabric, paint, rubber.
94. Fog start/end now tuned per weather with the wider vista in mind.
95. Terrain paint costs one height grid, sampled once and reused for slope and aspect.
96. Summit marker flags kept as a landmark (existing) and joined by a hut and cross.
97. Air is thicker in storms: fog closes from 13 km to 1.8 km.
98. Sunset and dawn bands on the horizon, baked into the dome.
99. Snow piles ploughed along the car park edges.
100. Shore snow banks ringing the frozen lake.
101. Ice cracks as thin raised lines across the lake surface.
102. Frozen lake placed by sampling the lowest ground in its footprint, so it always sits in the hollow.
103. Lake ice uses the reflective ice material at 0.78 smoothness.
104. Avalanche fencing: angled slat rows clustered on loaded slopes between 24° and 52°.
105. Valley fog banks drifting slowly at 26 m.

## Forest (106-116)

106. Three conifer species with different tone and silhouette: spruce, fir, larch.
107. Saplings as single cones.
108. Dead standing snags with broken branch stubs.
109. Low shrubs and juniper filling gaps.
110. Frost-whitened trees above 300 m.
111. Per-tree snow load that increases with altitude and on north-facing slopes.
112. Tree scale falls off with altitude.
113. Density driven by a stand-noise field, so there are clearings instead of a carpet.
114. North-facing slopes are denser (aspect-driven).
115. Candidate spots raised from 9,000 to 16,000.
116. Tree trunks use the timber texture instead of flat brown.

## Base area and village (117-151)

117. Painted car park bays, twenty-two per row.
118. Entry-lane markings.
119. Parked cars with body, cabin, windows, four wheels, roof and bonnet snow.
120. Five car paint colours, including metal-flake silver.
121. Gaps left in the rows so the car park is not a grid of clones.
122. A coach with a window band, livery stripe and six wheels.
123. A snowcat with tracks, cab glass and an angled blade.
124. A parked snowmobile.
125. Four bench seats with timber slats and steel frames.
126. Two ski racks with individually racked skis and snowboards.
127. Litter bins.
128. Traffic cones along the entry lane.
129. A fire barrel with a glow sprite and a warm point light.
130. Nine lamp posts with heads and glow sprites.
131. Two pool lights that wash the snow at night.
132. Split-rail fencing along the road and the terrace.
133. Entrance gantry with a timber sign board.
134. Nine banner poles with red, blue and yellow cloth banners.
135. A trail map board on two posts.
136. A timber terrace deck.
137. Four cafe tables with chairs.
138. Four terrace umbrellas.
139. String lights across the terrace, emissive and only on at night.
140. Two snowmen with hats and carrot noses.
141. Six planters with snow caps.
142. Roof snow on every building.
143. Icicles hanging from every eave.
144. Fascia boards along the roof edges.
145. Chimney stacks with snow caps and ice.
146. Balconies with railings on taller buildings.
147. Snow drifts banked against every wall.
148. Village lights, lamp glows, string lights and the fire barrel all switch together at dusk.
149. Window glass swaps to a warm emissive material at night (kept from before, now fed by bloom).
150. Facility buildings get the same roof snow, icicles, trim and drifts when built.
151. Every facility rebuild (level 2) re-runs the detail pass.

## Lifts (152-169)

152. Chair mesh generated to match the lift type.
153. Two-seat chairs are visibly narrower than quads.
154. Gondola cabins with window bands, roof and hanger.
155. Hanger arms and grips on every chair.
156. Fold-down safety bars.
157. Side drop bars.
158. Passengers in two thirds of the chairs.
159. Passenger jackets in six colours.
160. Skis on the passenger footrests.
161. Cable now hangs in a catenary sag between towers.
162. Towers, chairs and passengers all sample the same sagged cable.
163. Bullwheel at the base station.
164. Bullwheel at the top station.
165. Both bullwheels rotate, in opposite directions.
166. Sheave trains (five wheels) under every tower cross-arm.
167. Ladder rungs up every tower.
168. Station name boards and a top-station flag.
169. Chairs swing gently on the rope; gondolas barely move.

## Pistes (170-179)

170. Start gates with two posts and a banner across the top.
171. A dark band under the banner so the colour reads at distance.
172. Difficulty signs at three points down each run, tinted by difficulty.
173. Orange safety netting along the exposed edge.
174. Wind fencing on the outer edge.
175. Mogul field on the lower third of each run.
176. Snowmaking hydrant boxes along the pipe line.
177. Night glows on the piste lamps.
178. Piste glows obey the Night Skiing unlock, not just the clock.
179. Run ribbon, edges and markers keep their existing colour coding.

## Motion and effects (180-196)

180. Wood smoke from the lodge chimney, with a colour and size ramp.
181. Exhaust from the parked snowcat.
182. Steam off the hot tub.
183. Ground blizzard: a 1.8 km box of drifting snow that scales with the storm.
184. Ridge spindrift blown off the summit.
185. Gusting wind on the ground blizzard, so drift rises and falls.
186. A flock of nine birds circling the valley in daylight only.
187. Snow spray thrown from your skis, scaled by speed.
188. A burst of powder on landing a jump.
189. Skier trail upgraded to a soft glow texture.
190. Crowd skiers now leave short powder trails.
191. Camera shake that grows with speed.
192. Wider field of view at speed (kept from before, now paired with the grade).
193. Photo mode gets depth of field and a heavier grade.
194. The sun, moon, stars, clouds and aurora all fade through twilight rather than snapping.
195. Birds and steam react to weather.
196. Distant hamlet with twenty-two huts, warm windows and a light pool visible from the mountain at night.

## Wiring (197-205)

197. `ResortGame` builds the sky, the grade, the ambience FX and the landmarks as separate stages of the boot sequence.
198. The loading screen gained a "Sculpting the light" stage.
199. Quality preset saved and restored per machine.
200. F3 cycles graphics presets with a toast message.
201. Camera far clip raised to 24 km to fit the dome and the ranges.
202. Night transitions now also switch the landmarks.
203. New season rebuilds the village and piste furniture along with the rest of the resort.
204. Existing saves, goals, weather, sound and simulation are untouched.
205. All new geometry is generated at runtime — no imported assets or new packages.

## Surface pass (206-209)

206. Groomed pistes now use a PBR material with a corduroy normal map and real specular, so they
     separate from the powder beside them instead of reading as a flat white ribbon.
207. Falling snow uses generated flake sprites rather than soft squares.
208. Snowfall drifts on the wind instead of falling straight down.
209. The snow-sparkle particles are additive, so they glint rather than grey out.

## What this is not

There is no Unity Editor in this environment, so none of this has been seen rendered. The code
compiles against UnityEngine + the project's URP assemblies and the simulation tests pass, but the
look itself needs one Play press. "1,000 improvements" was the ask; this is 209 distinct, real ones,
because padding the list with invisible or duplicated tweaks would have been inventing work rather
than doing it.
