# DEAD SIGNAL: QUARANTINE RUN

A complete 2D top-down survival-horror extraction game for **Unity 6.7 (6000.7.1f1)**.

You are an operative trapped inside Quarantine Zone 07. The evacuation relay is offline, the
streets are full of infected, and the only way out is through the south-east gate. Find the
security keycard, bring the relay online, and reach extraction before the zone finishes you.
Five sectors are playable from the main menu's **LEVEL SELECT**; all are open from the start.

Everything in the project — both scenes, all prefabs, the map, UI, lighting, audio wiring and build
settings — is generated from source by an editor tool, so the game can be rebuilt from a clean
checkout without hand-editing scene YAML.

---

## Quick start

**Open the project**

1. Open `C:\Users\lovin\Projects\Unity\dead_signal_quarantine_run` with Unity 6.6.
2. Open `Assets/_Project/Scenes/MainMenu.unity`.
3. Press **Play**.

From the main menu, **START RUN** launches Quarantine Run directly. **LEVEL SELECT** lists all
five sectors; pick any row to deploy, or press Esc / Close to return.

**Run the build**

The Windows 64-bit build is produced at:

```
Builds/Windows/DeadSignal.exe
```

Run `DeadSignal.exe` from that folder. Do not move the executable away from its `DeadSignal_Data`
folder.

---

## Controls

| Input | Action |
|---|---|
| `W A S D` / arrow keys | Move |
| `Left Shift` / `Right Shift` | Run (faster, much louder) |
| `E` | Interact / collect / activate |
| `Esc` | Pause / resume |
| `F3` | Toggle the read-only AI debug overlay |

The game is designed for keyboard and mouse. Menu buttons also work with the mouse.

---

## Objective chain

1. **Security Office (north-west)** — collect the security keycard.
2. **Control Room (north-east)** — activate the evacuation relay. The relay is locked without the keycard.
3. **Extraction Hall (south-east)** — enter Gate 07 after the relay comes online.

The HUD always shows the current objective, the straight-line distance to its target, and the status
of the keycard, relay and gate. Objective transitions also fire an on-screen banner and a sound cue.

Failing any step is recoverable; dying is not. Health does not regenerate.

---

## Levels

Every level is a self-contained 44 × 34 scene generated from an editor definition. All use the
same keycard → relay → gate chain, the same Security Office (north-west), Control Room
(north-east) and Extraction Hall (south-east) room grammar, and the same enemy rules. Difficulty
rises only through layout, zombie count and their existing hearing stats.

| # | Level | Scene | Zombies | Difficulty | Layout and mood |
|---|---|---|---|---|---|
| 1 | Quarantine Run | `QuarantineLevel` | 8 | Baseline | Original streets, service yard and storage block; cold green-grey lamps. |
| 2 | Triage Ward | `Level2_TriageWard` | 7 | Standard | Cramped clinic bays, pharmacy shelves and a narrow central corridor; clinical cyan/green light. |
| 3 | Dead Market | `Level3_DeadMarket` | 9 | Elevated | Open bazaar of stall blocks, cross-alleys and scattered crate cover; warm amber/red lamps. |
| 4 | Transit Hub | `Level4_TransitHub` | 9 | Elevated | Looping concourse around a sealed ticket hall, long arcades and station furniture; steel-blue light. |
| 5 | Black Archive | `Level5_BlackArchive` | 10 | Severe | Dense vault stacks and a long outer route from relay to gate; dark red emergency light. |

### Quarantine Run layout (original)

The level is a 44 × 34 m authored grid (`LevelGrid`), rendered with Kenney tiles and lit with URP 2D
lights:

- **South-west — Maintenance Entrance.** Player spawn, tight interior, one patrolling zombie.
- **North-west — Security Office.** Keycard, console props, one guard.
- **North-east — Control Room.** Relay terminal, consoles, guarded approach.
- **South-east — Extraction Hall.** Gate 07, locked until relay activation.
- **Centre — Service Yard / Storage Block.** Open yard with crate cover and a walled storage shortcut.
- **West / east avenues and north service road** connect the rooms and create flanking routes.

Walls, crates, and consoles use real 2D colliders on the `Wall` layer. Doorways are two metres wide
so both the player and zombies path through them cleanly.

---

## AI architecture

### Finite-state machine

Each zombie runs its own `ZombieBrain` FSM with five states:

| State | Behaviour |
|---|---|
| **Wander** | Picks random walkable points around its home position and patrols. |
| **Investigate** | Moves to the last heard noise, looks around, then gives up after a timeout. |
| **Alert** | Briefly freezes and faces the player after first seeing them, then commits to the chase. |
| **Chase** | Directly pursues the player while visible; attacks inside bite range. |
| **Search** | After losing sight, moves to the last known position and checks several nearby points before returning to patrol. |

Transitions are exposed in the debug overlay, including the reason for the last transition.
On first contact a zombie may shriek to pull the horde toward the player's position. Close in,
zombies lunge in short bursts, flank from opposite sides while far away, and deliver a
body-contact bite through physics collision even if their path follower is between decisions.

### Perception

- **Vision:** range, field of view, and a `Physics2D.Linecast` occlusion test against the `Wall`
  layer. Zombies only see the player with clear line of sight inside the cone.
- **Hearing:** a static `NoiseSystem` event bus. The player emits noise on footsteps (walking is
  quieter than running), when hurt, and when objectives are used. Each zombie compares the noise
  radius to its own distance and hearing sensitivity.
- **Memory:** the last known player position and its age are retained after sight is lost; the
  search state uses that memory instead of instantly forgetting the player.

### Pathfinding

`GridPathfinder2D` builds a 0.5 m A* grid at runtime for every level:

- Floor cells come from the authored `LevelGrid` rows.
- Cells are additionally tested with `Physics2D.OverlapBox` against wall colliders, so crates and
  consoles are automatically treated as cover.
- Diagonal movement is blocked through wall corners.
- Paths are smoothed with linecasts and recalculated on a throttle.
- Steering adds zombie separation so the horde does not stack into a single point.

### Debug overlay

Press **F3** in the Game view or in a build. The overlay is drawn with IMGUI and is explicitly
**read-only**: it does not modify AI state, paths, or gameplay values. It shows:

- Vision cone and field of view (yellow)
- Hearing radius (blue)
- Current A* path and destination (orange)
- Last known player position (red X)
- Current line of sight (green/red line)
- Per-zombie state, memory age, transition reason, path length and next waypoint
- The most recent noise event and its radius

---

## Project structure

```
Assets/_Project/
  Editor/
    GameBuilder.cs            Folders, layers, asset import, material, prefabs, main menu,
                              build settings entry point
    LevelDefinition.cs        Editor-only level data model (map, spawns, palette, lights, zones)
    LevelCatalog.cs           All five level definitions and authored ASCII map grids
    GameBuilderUI.cs          Shared UI helpers + main-menu screens/modals
    GameBuilderGameplay.cs    Per-level scene generator: floors/walls/props/lights, entities,
                              gate, navigation validation, Windows build
    GameBuilderHUD.cs         Gameplay HUD, prompt, banners, pause/victory/defeat screens
  Scenes/
    MainMenu.unity            Main menu, settings, how-to, credits
    QuarantineLevel.unity     The playable level
    Level2_TriageWard.unity   Triage Ward (cramped medical bays)
    Level3_DeadMarket.unity   Dead Market (open bazaar with stalls and cover)
    Level4_TransitHub.unity   Transit Hub (looped concourse)
    Level5_BlackArchive.unity Black Archive (dense vault stacks)
  Prefabs/
    Player.prefab             Rigidbody movement, health, interaction, light
    Zombie.prefab             Perception, separation, FSM brain
    Keycard.prefab            Floating pickup with glow and world label
    RelayTerminal.prefab      Console, status light, world label
  Scripts/
    AI/                       GridPathfinder2D, NoiseSystem, ZombieBrain,
                              ZombiePerception, ZombieSeparation
    Audio/                    AudioManager singleton (ambience, SFX, mix, PlayerPrefs)
    Core/                     GameManager (run state, pause, win/lose, scene flow)
    Debug/                    AIDebugController (F3 IMGUI overlay)
    FX/                       FloatingItem, PulseRing, FlickerLight2D
    Gameplay/                 LevelGrid, ObjectiveManager, KeycardPickup, RelayTerminal,
                              ExtractionZone, ZoneTrigger, InteractableBase, PropScatter
    Player/                   PlayerController2D, PlayerHealth, PlayerInteractor,
                              CharacterAnimator2D, CameraFollow2D, CameraShake2D
    UI/                       HUDController, MainMenuController, MenuButtonFeedback,
                              LevelSelectEntry
  Art/                        CC0 Kenney sprites, UI, and fonts
  Audio/                      CC0 interface sounds, zombie moans, ambience
  Settings/                   URP asset, 2D renderer, sprite-lit material
```

---

## Rebuilding the game

### From the editor

Use **Dead Signal → Rebuild Game**. This regenerates layers, sprite import settings, the shared
material, prefabs, the main menu and all five gameplay scenes, build settings, runs navigation
validation for every level, and logs the result. Use **Dead Signal → Build Windows Player** to
produce a fresh executable from the current scenes.

### From the command line

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\Users\lovin\Projects\Unity\dead_signal_quarantine_run" `
  -executeMethod DeadSignal.EditorTools.GameBuilder.BuildAll `
  -logFile "C:\Users\lovin\Projects\Unity\dead_signal_quarantine_run\Logs\level-build.log"
```

`BuildAll` rebuilds everything, validates all five levels, builds the Windows player containing
MainMenu plus all five gameplay scenes, and exits with code `0` on success. Run
`powershell -ExecutionPolicy Bypass -File tools/verify-levels.ps1` afterwards to check scenes,
menu bindings, build settings, player output and the navigation lines in the build log.

### Navigation validation

After each gameplay scene is generated, `ValidateNavMap`/`ValidateLevelConnectivity` runs a
breadth-first search over that level's authored floor mask from the player spawn to:

- the security keycard,
- the evacuation relay,
- the extraction gate approach.

It also verifies row dimensions, that the player spawn and every zombie spawn are on floor cells,
and that the zombie hearing array matches the spawn count. Results are written to the Console /
build log as `Nav OK: <scene> spawn -> ...` or `<scene>: level navigation validation FAILED`.
`BuildAll` only builds the player when all five levels pass.

---

## Runtime systems

- **GameManager** owns Playing / Paused / Victory / Defeat, cursor state, physics layer collisions,
  time scale, and scene transitions. Zombie–player collisions are enabled so bodies stay solid and
  contact bites fire; zombie–zombie collisions are disabled and separation steering spreads the
  horde. Each level scene stores its own scene name for Restart and its own intro banner.
- **HUDController** binds to `PlayerHealth` and `ObjectiveManager` events for health, objective,
  status lines, interaction prompts, zone banners, damage flash, and the fade-in. Its signal tag is
  set per level.
- **AudioManager** is a singleton with separate ambience, SFX and footstep sources. Master/music
  volumes and mute are persisted in `PlayerPrefs`.
- **URP 2D** provides the global ambient light, per-room point lights, flickering fixtures, the
  player's lamp, and the gate/relay glows.
- **Level select** is a generated main-menu modal. Each row is a `LevelSelectEntry` holding its
  scene name; clicking calls `MainMenuController.StartLevel`, which fades and loads that scene.
  All five levels are open immediately; no unlock state is stored.

---

## Acceptance checklist

- [x] Playable 2D top-down survival-horror level with a complete win/lose loop
- [x] A* pathfinding, per-zombie FSM, vision cone and occlusion, hearing/noise propagation
- [x] Read-only runtime AI debug overlay (F3) usable in builds
- [x] Three-step objective chain with HUD tracking and status states
- [x] Five playable levels (Quarantine Run plus Triage Ward, Dead Market, Transit Hub, Black Archive)
- [x] Main-menu LEVEL SELECT with all five levels open, per-level intro/HUD tag and same-level Restart
- [x] Main menu with How To Play, Settings, Credits; pause, victory and defeat screens
- [x] Keyboard controls, gamepad-free simple input, cursor handling
- [x] CC0 art/audio with full credits (`ASSET_CREDITS.md`)
- [x] Windows standalone build pipeline and navigation validation

---

## Credits

See **`ASSET_CREDITS.md`** for the complete asset table and license mapping. All third-party assets
are CC0. Built with Unity 6.7 and Universal Render Pipeline 2D.
