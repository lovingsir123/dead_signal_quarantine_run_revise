# More Levels and Level Menu — Design

Date: 2026-12-18
Status: Approved

## Intent

Extend DEAD SIGNAL: QUARANTINE RUN from one playable map to five, and let the
player choose any map from the main menu. The existing run — keycard, relay,
extraction gate, zombies, HUD and AI debug overlay — is the game; new content
must reuse it, not fork it.

## Goals

- Four new playable scenes plus the existing Quarantine Run: five in total.
- Each level has a distinct layout, lighting palette, room signage, spawn
  placement and difficulty by zombie count/hearing.
- A LEVEL SELECT panel on the main menu lists all five with number, name,
  sector, brief description, difficulty and zombie count.
- All five levels are open immediately. No unlock state, no new save data.
- Existing START RUN still starts Quarantine Run. How To Play, Settings,
  Credits, Quit, pause, victory, defeat and F3 overlay remain.
- Rebuilding through Dead Signal → Rebuild Game / BuildAll regenerates every
  level and the updated menu, and builds a Windows player containing all five.
- Restarting a run reloads that same level.

## Non-goals

- No new gameplay mechanics, enemy types, weapons, inventory, bosses or
  branching objectives.
- No new art or audio assets; use the existing CC0 Kenney tiles/UI/audio.
- No level-unlock progression, best times, star ratings or per-level saves.
- No change to player stats, attack values, noise radii, pathfinder rules,
  enemy FSM or objective order.
- No refactor of runtime AI/gameplay code beyond level-specific intro/tag text
  and menu scene selection.

## Approaches considered

1. **Parameterised editor builder (chosen).** Add an editor-only level
   definition and catalog. The existing GameBuilder emits one scene per
   definition from the same prefabs, runtime scripts and validation. New
   levels are data, not code branches inside runtime gameplay.
2. **Duplicate gameplay scripts per level.** Rejected: forks AI and objectives,
   violates "keep mechanics", multiplies fixes.
3. **One scene reconfigured at runtime from JSON.** Rejected: changes startup
   ordering for pathfinding and prop scattering, loses self-contained scenes,
   and adds runtime I/O for no player-visible gain.

## Design

### Level definitions (editor-only)

`Assets/_Project/Editor/LevelDefinition.cs` holds plain data: scene name,
title, sector, menu summary, difficulty label, HUD intro/tag copy, map rows
(bottom-first, 44×34), spawn/keycard/relay/gate/gate-approach positions,
zombie spawns and hearing, scatter-crate seed cells, additive props, consoles,
floor regions, signage, zone triggers, global/room lighting and camera
background.

`Assets/_Project/Editor/LevelCatalog.cs` owns the five definitions. Existing
Quarantine Run derives its rows from the current `BuildLevelMap()` and carries
its exact current coordinates, props, labels, zones and lights. The four new
maps are authored as 34-row top-first ASCII grids (`#` solid, anything else
floor). Map coordinates are 1 m cells in a 44×34 world.

### Builder flow

`GameBuilder.BuildAll` regenerates MainMenu, then builds one gameplay scene per
catalog entry, configures build settings from all six scene paths, validates
navigation for every level, and in batchmode builds the Windows player.
`BuildGameplayScene(LevelDefinition)` replaces the single hard-coded scene
body. Shared wiring stays identical for every level: same prefab instances,
systems, HUD, objectives, gate, PropScatter and AIDebug. Per-level fields set
scene name for Restart, intro banner, HUD tag, zombie count/hearing and gate
position. `ValidateLevelConnectivity()` is true only when every level passes.

### Levels

| # | Scene | Name / sector | Layout character | Zombies |
|---|---|---|---|---|
| 1 | `QuarantineLevel` | Quarantine Run — Zone 07 streets | Existing map, unchanged | 8 |
| 2 | `Level2_TriageWard` | Triage Ward — medical wing | Tight rooms, short corridors, clinical cyan/green light | 7 |
| 3 | `Level3_DeadMarket` | Dead Market — bazaar | Open stalls, crate cover, side alleys, amber/red light | 9 |
| 4 | `Level4_TransitHub` | Transit Hub — station | Looped concourse, long lanes, blue/steel light | 9 |
| 5 | `Level5_BlackArchive` | Black Archive — records vault | Dense archive stacks, long route, red emergency light | 10 |

All maps keep the functional room grammar needed by existing objective copy:
keycard in a north-west Security Office, relay in a north-east Control Room,
gate at the south-east Extraction Hall. Each is still a separate layout with
its own cover, routes and feel. Difficulty rises only through arrangement,
zombie count and the existing inspector `hearingRadius`; all other stats stay
at prefab defaults. New definitions also supply their own room labels, zone
entry banners and light placements.

### Menu

`GameBuilderUI` adds a LEVEL SELECT button between START RUN and HOW TO PLAY,
adjusting the six-button stack to fit. It opens a modal in the existing style:
five full-width selectable rows, each showing index, level name, sector,
one-line briefing, difficulty and zombie count. ESC or Close dismisses it.

`LevelSelectEntry` is a tiny runtime component on each row: it forwards the
row button click to `MainMenuController.StartLevel(sceneName)`. The existing
fade-then-load coroutine becomes `StartRunRoutine(string sceneName)`;
`OnStartRun` calls `StartLevel(gameplayScene)`. Only the chosen scene loads.

### Copy changes that are not mechanics

- `GameManager.introMessage` defaults to the current Maintenance Entrance text
  and is set per level.
- `HUDController.signalTag` defaults to the current message subtext and is set
  per level.
- Objective strings remain as-is so room roles stay consistent.

## Consequences

- Adding level six later means one catalog entry (map + data) and no runtime
  gameplay edits.
- Four new scene assets and four `BuildSettings` entries are generated; all
  are deterministic from the definitions.
- Runtime cost per level is the same class as today: A* grid, 7–10 zombies,
  one set of lights. No new subsystems.
- PropScatter's runtime random cover remains as in Quarantine Run. New levels
  keep generous doorways and the existing key-point clearances; build-time
  nav validation still checks the authored floor mask, as before.

## Verification

- Unity batchmode `GameBuilder.BuildAll` exits 0; log shows five
  `Nav OK: spawn -> ...` groups and a succeeded Windows build.
- Editor-level checks on every definition: 34 rows × 44 chars, required
  positions on floor, all targets reachable from spawn, all zombie spawns on
  floor, spawns not inside walls, unique scene names/titles, 5 levels.
- Play-mode check in the built player: main menu shows LEVEL SELECT, the panel
  lists all five, choosing a new level loads it with its HUD tag, and
  Restart/Main Menu return correctly; F3 overlay remains available.
- Existing Quarantine Run still loads and plays with its original HUD copy.
