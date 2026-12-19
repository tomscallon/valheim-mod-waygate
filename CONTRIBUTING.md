# Contributing / style

- Prefer LINQ (`Any`, `Where`, `Select`, `OrderBy`, …) over hand-rolled
  loops when it is more succinct and readable. Side-effect-only loops
  (IMGUI buttons, sequential `ZPackage` reads) may stay `foreach`, but
  look for the LINQ form first.
- Deduplicate: shared predicates/helpers over copy-pasted checks
  (e.g. `WaygateDestinations.IsActive` is defined via `For`).
- Keep `WaygateCore.cs` Unity-free so `tests/Waygate.Tests` runs
  without the game.
- Releasing: bump `WaygatePlugin.PluginVersion`,
  `package/manifest.json`, and `CHANGELOG.md` together.
- Build: `build.ps1` (Windows + r2modman) or `build.sh`
  (Linux/CI reference assemblies). Run the core tests before pushing.
