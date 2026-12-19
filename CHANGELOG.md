# Changelog

All notable changes to Waygate. Versions follow the mod version in
`WaygatePlugin.PluginVersion` and `package/manifest.json` — keep all three
in sync when releasing.

## [Unreleased]

### Changed

- Style pass: LINQ throughout (`Any`/`Where`/`Select`/`OrderBy`),
  deduplicated helpers (`ValidZdo`, `HasLocalAuthority`, `TakePending`,
  `CloseAndShrinkMap`, `Retint`). No behaviour change.

## [0.1.0] - 2026-12-19

First build. Compiled clean against Valheim 1.0.22 / Jötunn 2.30.2;
not yet tested in game.

### Added

- New build piece: **Waygate** (Hammer > Misc, Artisan Table in range).
  Recipe: 20 Fine Wood, 10 Greydwarf Eye, 4 Surtling Core,
  10 Black Metal, 10 Linen Thread.
- Purple portal visuals (particles, light, emissive) cloned from the
  vanilla wood portal; vanilla portals unchanged.
- Unique Waygate names in a namespace separate from vanilla portal tags
  (a Waygate may share a name with a vanilla portal pair). Anyone can
  rename with E; duplicate names are rejected.
- Step in to open the map: every other named Waygate is pinned,
  including in unexplored fog, with a distance-sorted destination list.
- Metal/ore blocked, same rule as vanilla portals, checked before the
  map opens.
- Unnamed Waygate, or the only named one: inert, like an unpaired
  vanilla portal.
- Server-owned registry + rename validation over RPC, so dedicated
  servers work (clients only receive nearby ZDOs). Mod required on
  server and all clients (`EveryoneMustHaveMod`, minor-version strict).
- Arrival cooldown so the destination Waygate doesn't reopen the map.
- Core naming/destination rules in Unity-free `WaygateCore.cs` with
  dependency-free checks in `tests/Waygate.Tests`.
- `build.ps1` (Windows + r2modman, auto-detects profile) and
  `build.sh` (Linux/CI against reference assemblies).
