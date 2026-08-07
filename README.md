# Signal Falloff

Signal Falloff is a Space Engineers mod experiment about unreliable remote
information. Local sensor truth stays exact. Information delivered over a weak
or distant link can become imprecise, drift slowly, or appear stale.

The mod deliberately separates three concerns:

1. **Truth** — the exact value owned by a sensor or block.
2. **Transport** — the source, receiver, time, and eventual antenna/link quality.
3. **Presentation** — the degraded value shown to a remote consumer.

This first foundation implements the session lifecycle and a deterministic,
smoothly varying numeric-degradation core. It does not yet intercept or replace
any vanilla terminal, inventory, camera, GPS, or programmable-block behavior.

## Layout

- `Data/Scripts/SignalFalloff/` — source files runtime-compiled by Space Engineers.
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

## First playable slice

The intended first consumer is one remote numeric reading, such as battery
charge. A later integration pass will define exactly how the source and receiver
are selected and how antenna/link quality is measured before exposing that value
through a custom display or API. Vanilla values remain untouched until that
boundary is deliberately designed.
