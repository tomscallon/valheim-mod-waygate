# Waygate (Valheim mod scaffold)

A late-game portal tier for Valheim. Vanilla portals stay as they are —
cheap, paired by tag. A **Waygate** is one expensive portal per hub:
name it (unique), step in, pick any other Waygate on the map.

- Purple visuals, separate name namespace (can match a vanilla portal tag)
- Recipe: 20 Fine Wood, 10 Greydwarf Eye, 4 Surtling Core,
  10 Black Metal, 10 Linen Thread; Artisan Table in range to build
- Metal/ore blocked, same rule as vanilla portals
- Destinations in unexplored fog are fine, same as regular portals
- Unnamed, or the only named Waygate: inert, like an unpaired portal
- Anyone can rename

Design rationale and locked decisions: [DESIGN.md](DESIGN.md) · [CHANGELOG.md](CHANGELOG.md)

## Status

v0.1.0 — **compiled clean (0 warnings) Dec 19, 2026** against Valheim
1.0.22 publicized reference assemblies, Unity 6000.0 refs, Jötunn 2.30.2,
BepInExPack 5.4.2351 (Linux build via `build.sh`; core-rule tests pass).
Not yet run in game. Caveat: publicized refs make private members look
public at compile time — the one uncertain field (`ZDOMan.m_objectsByID`)
is accessed via reflection, everything else used is public API other
mods rely on, but first launch is still the real test.

Known scaffold limits:

- Destination selection is a list overlay on the open map (pins are
  shown); clicking pins directly is milestone 2.
- English-only strings, no localization tokens yet.
- Registry/rename go through server RPC, so dedicated servers should
  work in principle, but this is untested. Mod required on server + all
  clients (custom prefab).
- Prebuilt DLL + r2modman-importable zip in `dist/` (import via
  r2modman > Settings > Import local mod, or drop `Waygate.dll` into
  `BepInEx/plugins/Waygate/` in the profile).

## Layout

```
src/Waygate/
  WaygatePlugin.cs     BepInEx entry, piece registration, purple tint
  WaygateComponent.cs  hover / rename / entry behaviour, trigger
  WaygateRegistry.cs   server-owned registry + rename validation (RPC)
  WaygateMap.cs        map pins + destination list + teleport
  WaygateCore.cs       Unity-free naming/destination rules
tests/Waygate.Tests/   dependency-free checks for WaygateCore
package/               Thunderstore manifest template
```

## Build (Windows + r2modman)

Prereqs:

- Valheim via Steam
- r2modman profile with **BepInExPack Valheim** + **Jötunn** installed
- .NET SDK + .NET Framework 4.8 targeting pack (Visual Studio / Build Tools)

```powershell
.\build.ps1                 # auto-detects the profile containing Jotunn
.\build.ps1 -ProfileName QoL
```

That builds and deploys `Waygate.dll` to
`%APPDATA%\r2modmanPlus-local\Valheim\profiles\<Profile>\BepInEx\plugins\Waygate\`.
Launch modded from r2modman; check `BepInEx\LogOutput.log` in the profile
for `Waygate loaded.` / `Waygate piece registered`.

Paths, if you build by hand: game assemblies come from the Steam install
(`VALHEIM_INSTALL`), BepInEx/Jötunn come from the r2modman **profile**
(`R2_PROFILE`) — under r2modman they do not live in the game folder.
Jötunn sits at `BepInEx\plugins\ValheimModding-Jotunn\Jotunn.dll` in the
profile. The csproj errors with the exact missing path if any are wrong.

Core-rule checks (no game needed):

```powershell
dotnet run --project tests/Waygate.Tests
```

## First in-game test checklist

1. Hammer > Misc shows Waygate near Artisan Table; recipe as above.
2. Build two, name them; duplicate name is rejected.
3. Third unnamed / only-one-named: stepping in does nothing, no swirl.
4. Step in named gate: map opens, destination pins visible (incl. fog),
   list sorted by distance; travel lands in front of destination,
   facing outward, map doesn't reopen.
5. Carrying Black Metal: blocked message, map doesn't open.
6. Vanilla portal with same name as a Waygate: no interference.
7. Dedicated server: client sees distant Waygates; rename from client.
