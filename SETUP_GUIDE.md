# OutDrift: Setup Guide (version 2)

The game is called **OutDrift** (`GameInfo.Title` in `Assets/_Project/Scripts/Core/GameTypes.cs`).

The project arrives **already built**:
- three scenes, every prefab, material, model and sound, and the new skybox
- concept art renders: `Tools/Blender/Previews/v2/`
- screenshots from the automated play test: `Screenshots/`

Steps 1–3 are all you need to play.

---

## 1. Requirements

| Tool | Version | Needed for |
|---|---|---|
| Unity Hub + **Unity 6000.3.30f1 LTS** | 6.3 LTS | the game |
| Packages (already in `Packages/manifest.json`) | URP 17.3, Input System 1.20, uGUI 2.0 (TextMesh Pro) | nothing to install |
| Blender 5.3 (optional) | | only to edit or regenerate models and the sky |

> **Keep the project folder path short**, for example `D:\OutDrift`. Windows has a 260-character path limit. In a deeply nested folder, Unity fails to unpack some package files and the scripts or UI text break.

## 2. Open the project

1. Copy the `OutDrift` folder somewhere short, such as `D:\OutDrift`.
2. Unity Hub > **Add > Add project from disk** > choose the folder > open with **6000.3.30f1**.
3. The first open re-imports everything (the `Library` folder isn't included). This takes a few minutes.
4. If Unity asks to enable the new Input System backends, click **Yes**.

## 3. Play

1. Project window: `Assets/_Project/Scenes/MainMenu`, then double-click it.
2. Press **Play**. The menu buttons:
   - **Start:** the story transmission types itself out (SPACE finishes a line or moves on, Esc skips), then a 3-2-1 countdown and the Endless Run.
   - **Multiplayer:** two players on one keyboard, split screen, best of 3 in the arena.
   - **Shop:** spend crystals on Health Plating, Weapon Core and Power Cells.
   - **Controls:** what every key does.
   - **Quit**
3. Pressing Play always starts from the Main Menu, whichever scene is open (Tools > OutDrift > Play From Main Menu turns this off, so a scene can be tested on its own; EndlessRun then skips the story).

**Controls**

| Action | Endless Run | Player 1 (green) | Player 2 (orange) | Gamepad |
|---|---|---|---|---|
| Move / fly | W A S D | W / S forward and back, A / D turn | I / K forward and back, J / L turn | Left stick |
| Climb / dive | n/a | Q / E | U / O | Right stick, LB / RB |
| Fire | Space | F | H | RT |
| Boost / dash | Left Shift | G | ; | A |
| Abilities (energy 30 / 60 / 100) | n/a | Z / X / C | B / N / M | X / Y / B |
| Pause | P or Esc, or the button in the top right | P or Esc | P or Esc | Start |

**Build for the browser (CrazyGames):** Tools > OutDrift > Build WebGL (browser) writes `Builds/WebGL` (needs the WebGL Build Support module). See `CrazyGames/SUBMISSION.md`. For itch.io use Tools > OutDrift > Build WebGL (itch.io), which writes `Builds/WebGL-itch`; zip its contents and upload.

**Build a playable .exe:** File > Build Profiles > Windows > Build. The three scenes are already in the build list, in order: MainMenu, EndlessRun, VersusArena.

---

## 4. What's in the game

**Endless Run.** The game runs like a classic vertical shooter, in a fixed rhythm:

> enemy **wave** → short breather → planned **obstacle layout** (war ruins) → next wave … every **5th wave** is the boss

- **Enemies:** dark, worn war machines with red-orange glow, so they never blend into the purple sky.

  | Enemy | Size | Hits to kill (base Blaster) | Behaviour |
  |---|---|---|---|
  | Drone | 3.2 m | 1 | flies in V and line formations |
  | Fighter | 5 m | 4 | holds ahead, fires aimed pairs |
  | Kamikaze | 3 m | 3 | flashes amber, then rams |
  | Gunship | 10 m | 18 | sways and fires 5-shot fans; always drops a power-up |
  | Flagship 2187 (boss) | 39 m | 3 red weak points × 15 | every 5th wave; 25% tougher each time |

- **Layouts:** Cruiser Crossing, Gate Run, Minefield, Wall Breach (switching lasers), Debris Belt, Meteor Shower, Crystal Canyon.
- **Crystals** are scattered through open, safe space as trails and clusters, never near hazards. The crystals on meteors are decoration.
- **Meteors:** real physics. They bump each other and the ship, which costs 5 / 10 / 15 health. Large ones split into small ones when shot.
- **Drops:** enemies leave crystals (the cluster is worth 5) and power-up pods:

  | Pod (core colour) | Effect |
  |---|---|
  | Fire Rate (cyan) | faster shooting, up to 3 levels |
  | Spread (blue) | 3, then 5 shots per volley |
  | Shield (lavender) | 8 s shield |
  | Power Shot (white) | 10 s of piercing, almost one-shot-one-kill shots |
  | Laser (rose) | 4 s twin lasers |
  | Repair (green) | +30 health |

- **The gun starts weak:** a slow single shot. Fuel is unlimited. You have one life.

**Multiplayer.**
- Both ships are identical: 120 health, the same gun and the same abilities. Only the glow colour differs (green and orange).
- There is no fixed distance: fly right up to your rival or far away. The only rule is a 10 m minimum so the ships don't overlap.
- Each player has their own camera and crosshair.
- Energy comes from hits, damage taken and crystals. It pays for Homing Missiles (30), Shield (60) and Cluster Bomb (100).

---

## 5. How the project was built (and how to rebuild it)

| Step | Tool | Output |
|---|---|---|
| Version 2 models (21) | `Tools/Blender/build_models_v2.py` (shapes in `models_v2.py`) | `Assets/_Project/Models/<Category>/*.fbx` |
| Version 3 models (23): enemy fleet, obstacles, meteors, power pods, Repair Kit, abilities, PvP arena | `Tools/Blender/build_models_v3.py` (shapes in `models_v3.py`, built from the concept sheets in `Tools/Blender/Concepts`) | `Assets/_Project/Models/<Category>/*.fbx` (replaces the v2 versions of the same models) |
| Player fighters (3): Player Ship, Duel Ship Green, Duel Ship Orange, with baked 2K metal textures | `Tools/Blender/build_fighter.py` (shapes and materials in `models_fighter.py`, built from `Tools/Blender/Concepts/ship-*.jpg`; add `preview` for quick comparison renders) | `Assets/_Project/Models/Ships/*.fbx` and `Assets/_Project/Textures/Ships/*` (run after the version 2 models, which it replaces) |
| Skybox | `Tools/Blender/build_sky_v2.py` | `Assets/_Project/Textures/Space Sky.png` (4096×2048) |
| Concept sheets for review | `Tools/Blender/render_concepts.py` | `Tools/Blender/Previews/v2/*.png` |
| Sound effects | ElevenLabs (chosen takes, trimmed and levelled); `Tools/Audio/make_sfx.py` only fills in missing files | `Assets/_Project/Audio/SFX/*.wav` |
| Everything in Unity | **Tools > OutDrift > Build Everything** | materials, prefabs, Duel Ship data, 3 scenes |

**Regenerate assets (PowerShell, from the project folder):**

All models (run version 2 first, then version 3, which replaces the redesigned ones):
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_models_v2.py
```
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_models_v3.py
```
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_fighter.py
```
Only some models:
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_models_v3.py -- "Enemy Boss" "Power Laser"
```
Skybox (add `planet` after the file name for a ringed planet):
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_sky_v2.py -- "Assets/_Project/Textures/Space Sky.png" 4096
```

Then in Unity: **Tools > OutDrift > Build Everything**.

> Build Everything **overwrites** the prefabs and scenes it made. Once you start arranging scenes by hand, stop re-running it, or change the builder code (`Scripts/Editor/OutDriftBuilder.cs` and `OutDriftSceneBuilder.cs`) instead.

---

## 6. Lighting and look (from the palette sheet)

- **Sky:** dark navy to void black with a diagonal nebula band: a warm cream-pink core, dark dust lanes, and teal and magenta clouds. Skybox/Panoramic, exposure 1.0, rotation 115°.
- **Key light:** #F4F0FF, intensity 1.25, rotation (38, -32, 0), soft shadows.
- **Rim light:** violet #B58CFF, intensity 0.7, from the front. It outlines ships and enemies against the dark sky.
- **Ambient:** Trilight. Sky #343666, Equator #23244A, Ground #12142C.
- **Fog:** Exponential, Obsidian Navy #0E1122, density 0.0055 in Endless, 0.0018 in the arena. Distant things fade instead of cluttering.
- **Post-processing:** ACES, Bloom (threshold 0.95, intensity 0.9), Post Exposure +0.35, Saturation +8, Vignette 0.25.

| Colour | Hex | Use |
|---|---|---|
| Void Black / Obsidian Navy / Midnight Indigo | #07070C / #0E1122 / #1A1B3A | sky, fog, UI panels |
| Cosmic Plum / Nebula Violet | #3B1E54 / #6E3482 | nebula |
| Electric Lavender | #A855F7 | shield, banners, crystal tips |
| Cyan Starlight | #38BDF8 | HUD, crosshair, player shots, crystal base |
| Neon Rose | #F472B6 | player ship glow, highlighted buttons, power timer |
| Threat red-orange | #FF5A36 | enemies, enemy shots, boss weak points (threats only) |
| Green / Orange | #3DDC6A / #FF8A3D | Multiplayer Player 1 / Player 2 |

---

## 7. Scene hierarchies

Names in `[brackets]` are scripts. `(prefab)` means a prefab instance from `Assets/_Project/Prefabs`.

### MainMenu
```
Sun, Rim Light, Post Processing (Volume)
Managers
    Audio Manager                  [AudioManager]
    Object Pool                    [ObjectPool]
Environment
    Menu Ship
        Turntable                  [Rotator]  14°/s, hover 0.15 m
            Player Ship            (model + pink Engine Flames)
    Ship Key Light, Ship Rim Light
    Crystal Rock ×2, Space Rock ×3  (prefabs, decoration)
Main Camera
Event System                       (InputSystemUIInputModule)
UI
    Menu Canvas                    [MenuController]
        Menu Column                Title, tagline, Main Panel (Start, Multiplayer, Shop, Controls, Quit),
                                   Best Score, Crystal Bank
        Shop Panel                 [UpgradeShop]  Health Plating, Weapon Core, Power Cells, Back
        Controls Panel             Start / Player 1 / Player 2 columns, Back
        Credits
```

### EndlessRun
```
Sun, Rim Light, Post Processing
Managers
    Audio Manager                  [AudioManager]  (ambience: Engine Hum)
    Object Pool                    [ObjectPool]
    Wave Director                  [WaveDirector]
    Game Manager                   [GameManager]
Player  (prefab)                   [PlayerInputReader, Health, WeaponSystem, AbilityEffects,
                                    EndlessShipController]
    Model                          (Player Ship: Hull, Canopy, Nacelles, Wings, Fins…,
                                    Muzzle Nose / Left / Right, Engine Left/Right Flame)
    Shield Bubble, Launch Point, Laser Left, Laser Right
Main Camera                        [CameraFollow]
Event System
UI
    HUD Canvas                     [EndlessHUD]
        Damage Flash, Status Panel (Health segments, Shield), Wave, Wave Banner,
        Crystal Panel, Pause Button, Weapon Panel (name, Rate / Spread pips, Power Timer),
        Crosshair (+ Pickup Message), Center Text, Boss Bar, Hint, Pause Panel, Results Panel
    Story Canvas                   [StoryIntro]  Story Panel (Story Text, Skip Hint)
```
The Wave Director creates enemies, obstacles, meteors, pickups and scenery at runtime from the Object Pool.

### VersusArena
```
Sun, Rim Light, Post Processing
Managers
    Audio Manager                  [AudioManager]
    Object Pool                    [ObjectPool]
    Arena Pickups                  [ArenaPickupSpawner]
    Duel Manager                   [DuelManager]  (Ship Data: Duel Ship)
Environment
    Arena  (prefab)                floor, stands, pylons, towers, control tower, rock cave
    Floating Rock 1–14  (Space Rock prefabs, high above)
    Wall Crystals 1–6  (Crystal Rock prefabs)
    Arena Glow, Stand Light ×3
Player 1 Spawn (0, 0, -30), Player 2 Spawn (0, 0, 30)
Player 1  (Duel Ship Green prefab)  [PlayerInputReader, Health, WeaponSystem, AbilityEffects,
                                     EnergyMeter, DuelShipController]
Player 2  (Duel Ship Orange prefab) same, Team Player2
Player 1 Camera                    [DuelCamera]  Viewport X 0,   W 0.5, AudioListener
Player 2 Camera                    [DuelCamera]  Viewport X 0.5, W 0.5
Event System
UI
    Duel HUD Canvas                [DuelHUD]
        per side: Title, Health, Energy (marks at 30 and 60), Round pips, Key + Ability 1–3,
        Boost bar, Crosshair;  Timer, Center Text, Pause Panel, Results Panel
```

---

## 8. Testing checklist

| Test | Expected |
|---|---|
| MainMenu: Start | Story types out; any key skips; HUD appears after it; countdown, then "SURVIVE" |
| Hold F | Slow single cyan shots fly to the crosshair |
| Shoot a drone | Dies in one hit; sometimes drops a crystal |
| Destroy a gunship | Power pod + crystals drop; pod shows "SPREAD UP" etc. under the crosshair |
| Ram a meteor | It tumbles away; health loses a segment |
| Shoot a large meteor | Splits into 3 small ones |
| Fly into the Defense Wall gap while the lasers are on | Damage; wait for the flicker and pass when off |
| Wave 5 | "WAVE 5 · FLAGSHIP 2187", boss health bar; destroy the 3 red glows; 20 crystals + 2 pods |
| Health reaches 0 | "SHIP LOST" results with wave, distance, score, crystals; best score saves |
| Shop | Prices 50 / 60 / 40; buying without enough crystals shows a message |
| Multiplayer | W / I fly forward and close the distance; A D / J L turn freely; F / H damage the other ship equally |
| Spend energy | Z / B missiles at 30, X / N shield at 60, C / M cluster bomb at 100 |
| Round time-out | Higher health % wins; first to 2 rounds wins; Rematch / Main Menu |

**Automated play test:**
- It ran every scene with a virtual keyboard: 150 s of Endless including two bosses, and a Versus round.
- It finished with **0 errors**.
- The first boss was defeated and waves continued to wave 10.
- Both duel ships took equal damage.

## 9. Troubleshooting

| Problem | Fix |
|---|---|
| Lots of "type or namespace not found" errors on first open | The folder path is too long, or the package cache is broken. Move the project to a short path, close Unity, delete the `Library` folder, and reopen. |
| Pink materials | Edit > Project Settings > Graphics: the render pipeline must be `PC_RPAsset` (URP). |
| Crystals look grey | The `OutDrift/Crystal` shader didn't compile. Check the Console, then reimport `Assets/_Project/Shaders`. |
| Text missing / TMP errors | Window > TextMeshPro > Import TMP Essential Resources. |
| Keyboard does nothing | Project Settings > Player > Active Input Handling = "Input System Package" or "Both". Click the Game view so it has focus. |
| Shots pass through things | Run Tools > OutDrift > Set Up Tags and Layers again (collision matrix). |
| Nebula band out of view | Materials/Space Sky > Rotation (the builder uses 115). |

---

## 10. Music and stings

| File (`Audio/Music`) | Plays during | Tempo / key | Loop |
|---|---|---|---|
| Menu Theme | Main menu | 82.6 BPM, A minor | 48 bars, 2.5 s crossfade |
| Story Theme | Story transmission | free time, drone | 86 s, 4 s crossfade |
| Run Theme | Endless Run waves | 130.2 BPM, D minor | 72 bars |
| Boss Theme | Flagship 2187 waves | 142.1 BPM, D minor | 72 bars |
| Duel Theme | Multiplayer | 152.2 BPM, A minor | 80 bars |

| File (`Audio/SFX`) | Plays when |
|---|---|
| Wave Start | A normal wave begins |
| Victory Sting | Flagship 2187 is destroyed, or a duel match is won |
| Round Win | A duel round is won (not match point) |
| Game Over | The Endless Run ends |

- Every loop is cut on whole bars of its measured tempo and crossfaded at the seam, so `AudioSource.loop` repeats it without a gap.
- To replace a track, overwrite the WAV with **the same file name** and run **Tools/OutDrift/Build Everything** (music imports as streamed Vorbis, stings stay stereo).
- Sound effects: a second take named `<Name> 2.wav` is picked up automatically and played at random. `Type Tick` plays as the story types; `UI Hover` plays when the menu highlight moves.
- Track volumes are set in the builder (`OutDriftSceneBuilder`, music list) and can be tuned on each scene's Audio Manager.
