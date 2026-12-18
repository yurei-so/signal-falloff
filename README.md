# Signal Falloff

Signal Falloff is a Space Engineers mod experiment about unreliable remote
information. Local sensor truth stays exact. Information delivered over a weak
or distant link can become imprecise, drift slowly, or appear stale.

The mod deliberately separates three concerns:

1. **Truth** — the exact value owned by a sensor or block.
2. **Transport** — the source, receiver, time, and eventual antenna/link quality.
3. **Presentation** — the degraded value shown to a remote consumer.

The playable slices distort distant GPS markers, add animated static to remote
camera views, and provide experimental narrow-cone lidar block definitions.
Nearby information remains exact, while distant information
drifts or becomes noisy as signal quality falls. No Programmable Block, terminal
property, or pasted script is required.

## Layout

- `Data/Scripts/SignalFalloff/` — source files runtime-compiled by Space Engineers.
- `Data/TransparentMaterials.sbc` and `Textures/SignalFalloff/` — camera-static overlay assets.
- `SignalFalloff.csproj` — optional local compile check against game assemblies.
- `tests/SignalFalloff.CoreTests/` — dependency-free checks for the degradation core.
- `dist/SignalFalloff/` — generated local-mod package linked into Proton.
- `modinfo.sbmi` — local mod metadata.

## Design invariants

- Link quality `1.0` always returns the exact input.
- Degradation is deterministic for the same source, receiver, time, and quality.
- Noise transitions smoothly between time buckets instead of rerolling every tick.
- Error is bounded by caller-supplied relative and absolute limits.
- The core never mutates the underlying true value.
- Original GPS coordinates are never modified or synchronized by the mod.
- Distorted proxy markers exist only on the local client and are removed on unload.

## Verify locally

Run the engine-independent checks:

```bash
dotnet run --project tests/SignalFalloff.CoreTests/SignalFalloff.CoreTests.csproj
```

Compile the mod against the installed game assemblies:

```bash
dotnet build SignalFalloff.csproj \
  -p:SpaceEngineersBin64=/media/alu52/GSSD/SteamLibrary/steamapps/common/SpaceEngineers/Bin64
```

In VS Code, run the default build task with `Ctrl+Shift+B`. The task compiles
the mod, runs the core checks, and refreshes `dist/SignalFalloff/`. Separate
tasks are also available for testing, packaging, and installing the Proton link.

The installed development link is:

```text
.../SpaceEngineers/Mods/SignalFalloff -> <repo>/dist/SignalFalloff
```

Enable `SignalFalloff` on a test world and inspect `SpaceEngineers.log` for
`SignalFalloff: session loaded.`

## Play the GPS falloff slice

1. Build with `Ctrl+Shift+B` and quickload or reload the test world.
2. Create a GPS marker and enable **Show on HUD**.
3. Move more than 250 m away from it.
4. Watch its HUD position drift as range increases.

Markers within 250 m are exact. Remote markers use the original GPS hash, player
identity, ten-second time bucket, and link quality to produce deterministic,
smooth drift of at most 2 km. Markers below 5% quality disappear from the HUD.

For this first slice, quality falls linearly over 50 km using straight-line
distance. Antenna range, relays, obstructions, encryption, and deliberate
staleness are not modeled yet; they belong in the transport layer without
changing the truth or degradation layers.

The original GPS coordinates remain untouched. Because the public API has no
client-local operation for unregistering an existing HUD glyph, the prototype
temporarily synchronizes the original marker's **Show on HUD** state to off. It
restores that state when the marker returns to local range or the mod unloads.
The visible replacement is added with `AddLocalGps`, which is neither synchronized
nor saved. If the game exits abnormally before cleanup, the original marker may
need to be re-enabled manually in the GPS screen; its coordinates remain safe.

## Play the camera static slice

1. Place a camera block more than 250 m from your character.
2. Enter that camera's view.
3. The view gains animated monochrome static whose opacity increases with range.
4. At longer ranges, slower rolling scan lines and brief horizontal noise tears
   appear with increasing frequency.

Only the camera used by the local player is affected. Static reaches approximately
8.4% effective opacity at 50.25 km after the global overlay multiplier. It remains
a visual presentation effect: the camera block,
raycast behavior, networking, and world state are not modified.

Scan lines begin around 4.25 km and use a seamless 12-frame phase animation.
Glitch bursts begin around 14.25 km and remain
bounded to at most four additional billboards during their short active window.
They displace only the interference layer; the rendered world image is untouched.

All overlay materials are submitted once as invisible sub-pixel billboards at
world start, followed by a three-second settling window. Camera degradation stays
disabled during this prewarm so newly streamed texture frames cannot flash onscreen.

## Lidar groundwork

Signal Falloff adds two purpose-built scanners alongside the vanilla camera
blocks. The vanilla cameras remain available and unchanged.

- **Active Lidar Array (large grid):** 5 km range, 16-degree half-angle, 2 MW.
- **Compact Lidar Array (small grid):** 3 km range, 12-degree half-angle, 0.6 MW.

The experimental third-person point-cloud renderer is currently disabled. A
lidar's **View** action therefore uses the ordinary camera view while the next
presentation slice is designed around a projected grid. No custom spectator
camera, physics-ray scan, blackout mask, or wireframe draw pass runs in this
placeholder state.

The lidar currently coexists with Detection Equipment but is intentionally not
registered as one of its sensors. Detection Equipment's published sensor contract
does not expose a way to prohibit aggregators from consuming a registered sensor;
registering it would violate the single-lidar trade-off. A future upstream API for
non-shareable detections would allow tighter integration after the presentation
model is settled.

## Compact Detection Equipment avionics

When Detection Equipment is loaded, Signal Falloff registers seven alternative
small-grid control blocks through its published client-mod definition API:

- Compact Detection Aggregator
- Compact IFF Detection Aggregator
- Compact Detection HUD Controller
- Compact Detection Search Controller
- Compact Detection Tracker
- Compact Manual Sensor Controller
- Compact IFF Reflector

Every module is a separate 1x1x1 block using the vanilla small-battery chassis.
Detection Equipment requires these control blocks to use the conveyor-sorter
object-builder type, but the compact models have no conveyor ports and retain the
original blocks' functional role, component cost, and PCU. The original Detection
Equipment blocks remain available and unchanged.

If the Detection Equipment definition API is unavailable, the compact alternatives
are hidden from the build menu and Signal Falloff records that degraded state in
`SpaceEngineers.log`. The lidar and all other Signal Falloff features continue to
work without Detection Equipment.

## Sensor vision suite

The **Sensor Vision Suite** is a rear-face-only, exterior-mounted small-grid
camera block housed in the vanilla remote-control chassis. Its **View** action
deliberately replaces the optical world image with an opaque tactical background.
GPS markers and external HUD layers such as Detection Equipment contacts can
remain visible, turning the view into a representation of what the ship's sensor
network knows rather than what a camera can see.

The suite is a presentation endpoint only. It does not generate, aggregate, or
share detections, and it does not provide remote-control or autopilot behavior.
Its camera raycast range and recharge rate are both zero, so the block cannot be
used as a concealed vanilla optical camera. Detection Equipment remains optional;
without it, the view still displays ordinary GPS and other compatible HUD markers.
When Camera Panning is installed, the suite's tiny nonzero cone cap restricts that
mod's otherwise-unlimited freelook to a practically fixed boresight.

The block terminal exposes an LCD-style **Application** selector plus independent
foreground and background color controls. **Tactical Blank** provides the bare
sensor-contact view; **Artificial Horizon** adds a gravity-derived horizon and
fixed aircraft reference symbol. Every application also carries compact flight
instruments: a left-side speed tape and boxed readout in meters per second, plus
a right-side surface-altitude tape and boxed readout in meters. The altitude
readout shows dashes when no planetary surface elevation is available. Display
settings are stored in the block's
`[SignalFalloff.SensorVision]` Custom Data section. While Sensor Vision is active,
the controlled cockpit's vanilla horizon is temporarily suppressed and restored
to its previous value when the view exits. Keen's mod whitelist does not expose a
safe per-view switch for the vanilla targeting progress rings, so those remain
unchanged alongside GPS and external HUD layers.

Sensor Vision apps use a deliberately small internal presentation boundary:
`SensorVisionFrameModel` captures normalized sensor state without drawing it,
`SensorVisionCanvas` supplies aspect-correct normalized lines, rectangles, boxes,
scaling, and viewport clipping, and `SensorVisionRenderer` selects and lays out
the finite built-in apps. External HUD providers still own their contact glyphs;
future integrations should translate accessible contact data into the frame model
rather than querying sensors from inside app drawing code. This is not a general
LCD or terminal-app compatibility layer.
