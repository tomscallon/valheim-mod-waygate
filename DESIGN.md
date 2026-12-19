# Valheim Waygate — design draft

Working name: **Waygate** (alternatives: Nexus Portal, Grand Portal)

## Core idea

- New buildable portal type, separate from vanilla portals.
- Must be named (same naming interaction as vanilla: interact to set name).
- Walking into it opens the map; player picks another Waygate to travel to.
- No pairing: one Waygate per hub replaces a portal pair per hub-pair.
- Separate namespace: a Waygate can share a name with a vanilla portal pair.
- Purple visuals instead of vanilla red.
- Much more expensive than a vanilla portal; Plains-tier gate.

## Proposed recipe (v1, tunable)

Vanilla portal: 20 Fine Wood, 10 Greydwarf Eye, 2 Surtling Core, Workbench in range.

Waygate proposal:

- 20 Fine Wood
- 10 Greydwarf Eye
- 4 Surtling Core
- 10 Black Metal
- 10 Linen Thread
- Artisan Table in range to build

Notes:

- Black Metal can't travel through vanilla portals, so seeding a remote hub
  still requires a physical haul — the cost is logistical, not just numeric.
- Artisan Table already gates Black Metal smelting (Blast Furnace), so the
  station requirement mostly adds a Dragon Tear cost per remote build site.
  Consider dropping the station requirement if that feels like friction
  without a decision attached.

## Interaction model

- **Interact (E):** rename, reusing vanilla text-input UI.
- **Walk in:** open destination map instead of teleporting immediately.
  - Trigger volume intercepts entry; player is held / UI captures input.
  - Cancel (Esc / right-click) closes map, player steps back out.
  - Re-entry cooldown after arrival so the destination Waygate doesn't
    immediately reopen the map.
- **Arrival:** spawn in front of destination Waygate, facing outward,
  matching vanilla portal exit behaviour.

## Decisions (locked Dec 19, 2026)

1. **Unique names:** Waygate names must be unique within the Waygate
   namespace. Rename is rejected if the name is taken (trim whitespace,
   case-insensitive comparison, excluding self). Rejection keeps the old
   name and shows a message. Unnamed Waygates are allowed to exist but are
   inert: not listed as destinations, entering one does not open the map
   Unlike vanilla, unnamed Waygates never pair with each other.
2. **Restricted items:** metal/ore blocked, same rule as vanilla portals
   (respect the teleport-all-items world modifier if set). Check on entry,
   before opening the map, with the vanilla-style blocked message — don't
   let the player pick a destination and *then* refuse. The Stone Portal
   keeps its niche.
3. **Unexplored fog:** all named Waygates show as pins and can be travelled
   to, even in unexplored areas — same as regular portals, which already
   let you arrive somewhere you've never been. Pins + names render over
   fog; terrain exploration state is unchanged (arriving doesn't reveal
   the map beyond normal exploration around the player).

4. **Permissions:** anyone can rename/use (vanilla-like). No ward/creator
   restrictions in v1.
5. **Only one Waygate exists:** inert, like a vanilla portal without a
   partner — no map, no message spam, visuals in the inactive state.
   Same when unnamed or when every other Waygate is unnamed.

## Implementation sketch (BepInEx + Jötunn + Harmony)

- Clone `Portal_Wood` prefab under a new prefab name; strip/replace
  `TeleportWorld` behaviour with custom component so vanilla pairing logic
  never sees it. Separate namespace falls out of this naturally.
- Register as a custom build piece via Jötunn PieceManager with the recipe
  above and Artisan Table as crafting station requirement.
- Store name in the piece's ZDO (custom key). Destination registry =
  query ZDOs for the Waygate prefab hash; works for unloaded zones and
  syncs in multiplayer because ZDOs are server-replicated.
- Map UI is the hard part: reuse `Minimap` in a modal mode with custom pins
  for each registered Waygate, click pin → confirm → `Player.TeleportTo`
  destination position + forward offset. Fallback if Minimap reuse fights
  back: custom list UI sorted by distance (proven approach — see XPortal),
  then upgrade to map pins.
- Revalidate destination ZDO at teleport time (renamed/destroyed while
  map was open).
- Visuals: clone particle system + point light, retint purple; optionally
  darken frame material so it reads as a different tier at a glance.
- Multiplayer: all clients + server need the mod (custom prefab/ZDO).
  Server-authoritative registry via ZDOs; no custom RPC needed for v1
  beyond what ZDO sync gives us.

## Prior art / differentiation

- XPortal (and its predecessor AnyPortal) already let you pick a destination
  from a list — but they modify *all* vanilla portals, with no extra cost
  and no separate tier. Waygate's pitch is balance + coexistence: cheap
  paired portals early, expensive network portal late, map-first selection.
- If the goal is just "use it in my world," installing XPortal is the
  zero-code path. If the goal is building the mod, the separate-tier design
  is the interesting part.
