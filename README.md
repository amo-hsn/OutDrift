# OutDrift

**A 3D sci-fi space shooter built in Unity 6 (URP).** Fly a lone ship through a forgotten war zone, survive endless waves of old war machines, and battle a friend in split-screen arena duels.

![Main menu](Screenshots/Main%20Menu.jpg)

> *Year 2390. You took an unfamiliar route through the dark and it led you here. Two hundred years ago, a war burned through this zone. The war ended, but the machines that fought it were never told. Their clocks are frozen in 2187, and to them, you are the enemy.*

---

## Highlights

- **Two game modes**
  - **Endless Run:** a single-player, wave-based vertical shooter in 3D.
  - **Multiplayer:** a local two-player split-screen duel, best of three rounds.
- **Hand-designed wave director.** Enemy waves alternate with planned obstacle layouts built from war ruins. **Flagship 2187**, a boss warship with destructible weak points, arrives every fifth wave.
- **Progression loop:**
  - The gun starts weak.
  - Enemies drop power-ups: Fire Rate, Spread, Shield, Laser, Power Shot and Health.
  - Crystals buy permanent upgrades in the Shop.
- **Physics meteors** that collide with the ship and with each other, and split apart when shot.
- **Sci-fi menu and "transmission" story intro:** glowing frames, the Orbitron and Rajdhani fonts, a typing animation with a glowing cursor and live sound-wave bars. In-game there is a crosshair that shows where shots land and a minimal four-corner HUD.
- **Story-driven soundtrack.** Every track shares one 4-note "signal" motif, the beacon the old war machines still broadcast: a distant bell in the menu, a faint beacon under the story static, the lead hook in the run, a harsh brass broadcast from Flagship 2187, and a call-and-response between the two players in the duel. Stings mark wave starts, boss kills, round wins and game over.
- **Weathered, lit like real metal and rock.** A custom shader adds grime, scorch and dust patches, fine grain, panel seams, rivets and dents to every hull, wreck and meteor, with smoothness that follows the dirt. Low starlight with soft shadows, ambient occlusion, reflection probes, bloom on glowing parts only, ACES tone mapping, layered space dust and speed-scaled motion blur.
- **Procedural art pipeline.** Every 3D model and the nebula skybox are generated from Python scripts (Blender 5.3). Everything in Unity (materials, prefabs, scenes, UI) is built by one editor command.
- **Clean, documented code.** 48 gameplay scripts, each with a header that says what it does and which objects it attaches to. Object pooling, event-driven systems, ScriptableObject data and the new Input System.

| Endless Run | Boss fight |
|---|---|
| ![Endless Run](Screenshots/Endless%20Run.jpg) | ![Boss fight](Screenshots/Boss%20Fight.jpg) |

| Multiplayer duel | Story intro |
|---|---|
| ![Versus](Screenshots/Versus.jpg) | ![Story](Screenshots/Story%20Intro.jpg) |

---

## Gameplay

### Endless Run
- **The rhythm:** enemy **wave** → short breather → planned **obstacle layout** → next wave. Every fifth wave is **Flagship 2187**, which gets 25% tougher each time. After wave 10 the waves repeat with stronger enemies.
- **Enemies:**

  | Enemy | Behaviour |
  |---|---|
  | Drone | flies in V and line formations; one shot kills it |
  | Fighter | holds ahead and fires aimed pairs |
  | Kamikaze | flashes amber as a warning, then rams |
  | Gunship | armoured; fires shot fans and always drops a power-up |

- **Obstacle layouts:** Cruiser Crossing, Gate Run, Minefield, Wall Breach (timed lasers), Debris Belt, Meteor Shower, Crystal Canyon.
- **Crystals:** trails and clusters appear in safe, open space. Spend them in the Shop on Health Plating, Weapon Core and Power Cells.

### Multiplayer
- Two identical ships, green and orange: same health, gun and abilities.
- Free flight: nothing is locked onto your rival. Fly forward to close in, turn to line up a shot (a light aim assist helps when they are almost in the crosshair). Each player has their own chase camera, crosshair and a marker that shows where the rival is.
- Energy comes from landing hits, taking damage and collecting crystals. It pays for **Homing Missiles** (30), **Shield** (60) and **Cluster Bomb** (100).

### Controls

| Action | Endless Run | Player 1 (green) | Player 2 (orange) | Gamepad |
|---|---|---|---|---|
| Move / fly | W A S D | W / S forward and back, A / D turn | I / K forward and back, J / L turn | Left stick |
| Climb / dive | n/a | Q / E | U / O | Right stick / LB, RB |
| Fire | Space | F | H | RT |
| Boost | Left Shift | G | ; | A |
| Abilities | n/a | Z / X / C | B / N / M | X / Y / B |
| Pause | P or Esc | P or Esc | P or Esc | Start |

---

## Tech stack

| | |
|---|---|
| Engine | Unity **6000.3.30f1 LTS**, Universal Render Pipeline 17.3 |
| Input | Input System 1.20 (actions built in code, with keyboard and gamepad hot-plugging) |
| UI | uGUI + TextMesh Pro |
| Art | Blender 5.3 Python scripts (models, skybox, concept renders); UI frames drawn in code; a custom URP crystal shader |
| Fonts | [Orbitron](https://github.com/theleagueof/orbitron) and [Rajdhani](https://fonts.google.com/specimen/Rajdhani), SIL Open Font License (licence files in `Assets/_Project/Fonts`) |
| Audio | Original soundtrack built around one 4-note "signal" motif (generated with Suno, cut into beat-aligned seamless loops); sound effects designed with ElevenLabs in three families (clean hero weapons, gritty old war machines, glassy pickups/UI), trimmed and levelled for the game |

---

## Getting started

### Requirements
- **Unity Hub** with **Unity 6000.3.30f1 LTS** (any 6000.3 LTS version should work).
- Windows, macOS or Linux. The project has been built and tested on Windows.
- Optional: **Blender 5.3**, only to regenerate models or the skybox.

### Run in the editor
1. Clone the repository **into a short path** (Windows has a 260-character path limit that breaks Unity package extraction):
   ```powershell
   git clone https://github.com/amo-hsn/OutDrift.git D:\OutDrift
   ```
2. Unity Hub → **Add → Add project from disk** → pick the folder → open with Unity 6000.3. The first import takes a few minutes, because the `Library` folder isn't stored in Git.
3. Open `Assets/_Project/Scenes/MainMenu` and press **Play**.

### Rebuild everything (optional)
All prefabs, materials and scenes are generated by code. To rebuild them, run **Tools → OutDrift → Build Everything** in the Unity menu.

To regenerate the art with Blender:
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_models_v2.py
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_models_v3.py
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P Tools/Blender/build_sky_v2.py -- "Assets/_Project/Textures/Space Sky.png" 4096
```

---

## Deploying the game

### Windows / macOS / Linux build
1. **File → Build Profiles**, then pick your platform (for example **Windows**).
2. The scene list is already set: `MainMenu`, `EndlessRun`, `VersusArena`.
3. Click **Build** and choose an empty folder such as `Builds/Windows`.
4. Zip the output folder. On Windows it contains `OutDrift.exe`, `OutDrift_Data`, `UnityPlayer.dll` and `MonoBleedingEdge`.

Command-line build (CI-friendly):
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildWindows64Player Builds/Windows/OutDrift.exe
```

### Publishing
- **GitHub Releases:** create a release (for example `v1.0`) and attach the zipped build, so visitors can download and play.
- **itch.io:** upload the same zip as a downloadable Windows game, and use the screenshots from `Screenshots/` on the page.
- **WebGL (browser play):** switch the build profile to **Web**, build, and upload the folder to itch.io (as an HTML game) or GitHub Pages. Split-screen multiplayer needs a keyboard shared by both players.

---

## Project structure

```
Assets/_Project/
  Scenes/        MainMenu, EndlessRun, VersusArena
  Scripts/       Core, Combat, Player, Enemies, World, Managers, UI, Versus, Abilities, Data, Editor
  Prefabs/       generated: ships, enemies, obstacles, meteors, pickups, effects
  Models/        FBX exported from the Blender scripts
  Shaders/       Crystal.shader, Weathered.shader (URP)
  UI/            generated menu rail, button frames, grid and streak sprites
  Fonts/         Orbitron, Rajdhani (+ OFL licences) and their TextMesh Pro assets
  Textures/      Space Sky.png (4096×2048 panorama), baked ship textures, generated dust and light shaft textures
  Audio/         SFX, music, ambience
Tools/
  Blender/       model, skybox and concept-render scripts (+ Previews/ concept art)
  Audio/         sound-effect generator
Screenshots/
SCRIPTS_README.md   every script: purpose, objects it attaches to, settings, testing
SETUP_GUIDE.md      scene hierarchies, lighting, palette, testing checklist
```

### Architecture at a glance
- **WaveDirector** schedules waves, obstacle layouts, scattered crystals and the boss.
- **GameManager** runs the session state (story, countdown, playing, paused, game over), world speed and score.
- **Health** and **Pickup** raise static events (`AnyDied`, `AnyCollected`). Score, loot, energy and the HUD listen to them, so systems stay decoupled.
- **ObjectPool** reuses every shot, enemy, meteor, pickup and effect, so there are no runtime allocations.
- **PlayerInputReader** builds input actions per player in code, splitting one keyboard between two players and assigning gamepads automatically.

Full per-script documentation is in [SCRIPTS_README.md](SCRIPTS_README.md). Scene setup details are in [SETUP_GUIDE.md](SETUP_GUIDE.md).

---

## Play in the browser

Play OutDrift on itch.io: https://amo-x.itch.io/outdrift


A WebGL build for CrazyGames is made with **Tools > OutDrift > Build WebGL (browser)**. Store covers, preview videos and the full submission guide are in [CrazyGames/](CrazyGames/SUBMISSION.md). For itch.io or any other web host use **Tools > OutDrift > Build WebGL (itch.io)**, then zip the contents of `Builds/WebGL-itch` and upload it as an HTML game.

## Roadmap
- Options menu (volume, fullscreen, screen shake)
- Online leaderboard for Endless Run

## License
Copyright © 2026 amo-hsn. All rights reserved. This repository is not open source: no part of OutDrift may be copied, modified, redistributed or hosted without written permission. See [LICENSE](LICENSE).
