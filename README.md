# DEAD SIGNAL: QUARANTINE RUN

A complete 2D top-down survival-horror extraction game for **Unity 6.6 (6000.6.6f1)**.

You are an operative trapped inside Quarantine Zone 07. The evacuation relay is offline, the
streets are full of infected, and the only way out is through the south-east gate. Find the
security keycard, bring the relay online, and reach extraction before the zone finishes you.

Everything in the project — both scenes, all prefabs, the map, UI, lighting, audio wiring and build
settings — is generated from source by an editor tool, so the game can be rebuilt from a clean
checkout without hand-editing scene YAML.

---

## Quick start

**Open the project**

1. Open `C:\Users\lovin\Projects\Unity\dead_signal_quarantine_run` with Unity 6.6.
2. Open `Assets/_Project/Scenes/MainMenu.unity`.
3. Press **Play**.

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

## Level layout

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

Each zombie runs its own `ZombieBrain` FSM with four states:

| State | Behaviour |
|---|---|
| **Wander** | Picks random walkable points around its home position and patrols. |
| **Investigate** | Moves to the last heard noise, looks around, then gives up after a timeout. |
| **Chase** | Directly pursues the player while visible; attacks inside bite range. |
| **Search** | After losing sight, moves to the last known position and checks several nearby points before returning to patrol. |

Transitions are exposed in the debug overlay, including the reason for the last transition.

### Perception

- **Vision:** range, field of view, and a `Physics2D.Linecast` occlusion test against the `Wall`
  layer. Zombies only see the player with clear line of sight inside the cone.
- **Hearing:** a static `NoiseSystem` event bus. The player emits noise on footsteps (walking is
  quieter than running), when hurt, and when objectives are used. Each zombie compares the noise
  radius to its own distance and hearing sensitivity.
- **Memory:** the last known player position and its age are retained after sight is lost; the
  search state uses that memory instead of instantly forgetting the player.

### Pathfinding

`GridPathfinder2D` builds a 0.5 m A* grid at runtime:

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
    GameBuilderUI.cs          Shared UI helpers + main-menu screens/modals
    GameBuilderGameplay.cs    Map authoring, walls/props/lights, entities, gate, validation,
                              Windows build
    GameBuilderHUD.cs         Gameplay HUD, prompt, banners, pause/victory/defeat screens
  Scenes/
    MainMenu.unity            Main menu, settings, how-to, credits
    QuarantineLevel.unity     The playable level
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
                              ExtractionZone, ZoneTrigger, InteractableBase
    Player/                   PlayerController2D, PlayerHealth, PlayerInteractor,
                              CameraFollow2D, CameraShake2D
    UI/                       HUDController, MainMenuController, MenuButtonFeedback
  Art/                        CC0 Kenney sprites, UI, and fonts
  Audio/                      CC0 interface sounds, zombie moans, ambience
  Settings/                   URP asset, 2D renderer, sprite-lit material
```

---

## Rebuilding the game

### From the editor

Use **Dead Signal → Rebuild Game**. This regenerates layers, sprite import settings, the shared
material, prefabs, both scenes, build settings, runs the navigation validation, and logs the result.
Use **Dead Signal → Build Windows Player** to produce a fresh executable.

### From the command line

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\Users\lovin\Projects\Unity\dead_signal_quarantine_run" `
  -executeMethod DeadSignal.EditorTools.GameBuilder.BuildAll `
  -logFile "C:\Users\lovin\AppData\Local\Temp\opencode\ds_build.log"
```

`BuildAll` rebuilds everything, validates the level, builds the Windows player, and exits with
code `0` on success.

### Navigation validation

After the gameplay scene is generated, `ValidateLevelConnectivity` runs a breadth-first search over
the authored floor mask from the player spawn to:

- the security keycard,
- the evacuation relay,
- the extraction gate approach.

It also verifies that every zombie spawn is on a floor cell. Results are written to the Console /
build log as `Nav OK: spawn -> ...` or `Navigation validation FAILED`.

---

## Runtime systems

- **GameManager** owns Playing / Paused / Victory / Defeat, cursor state, physics layer collisions,
  time scale, and scene transitions. Zombie–player and zombie–zombie physics collisions are disabled;
  separation steering handles the horde.
- **HUDController** binds to `PlayerHealth` and `ObjectiveManager` events for health, objective,
  status lines, interaction prompts, zone banners, damage flash, and the fade-in.
- **AudioManager** is a singleton with separate ambience, SFX and footstep sources. Master/music
  volumes and mute are persisted in `PlayerPrefs`.
- **URP 2D** provides the global ambient light, per-room point lights, flickering fixtures, the
  player's lamp, and the gate/relay glows.

---

## Acceptance checklist

- [x] Playable 2D top-down survival-horror level with a complete win/lose loop
- [x] A* pathfinding, per-zombie FSM, vision cone and occlusion, hearing/noise propagation
- [x] Read-only runtime AI debug overlay (F3) usable in builds
- [x] Three-step objective chain with HUD tracking and status states
- [x] Main menu with How To Play, Settings, Credits; pause, victory and defeat screens
- [x] Keyboard controls, gamepad-free simple input, cursor handling
- [x] CC0 art/audio with full credits (`ASSET_CREDITS.md`)
- [x] Windows standalone build pipeline and navigation validation

---

## Credits

See **`ASSET_CREDITS.md`** for the complete asset table and license mapping. All third-party assets
are CC0. Built with Unity 6.6 and Universal Render Pipeline 2D.
