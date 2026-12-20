# OutDrift on CrazyGames: submission guide

Everything needed to submit OutDrift to CrazyGames as a **Basic Launch** (no CrazyGames SDK, no ads), and the checks the game was built to pass.

Developer portal: https://developer.crazygames.com/games
Requirements: https://docs.crazygames.com/requirements/intro/

## 1. Files to upload

| Item | File | Spec CrazyGames asks for |
|---|---|---|
| Game build | every file inside `Builds/WebGL` (made with Tools > OutDrift > Build WebGL) | Unity WebGL, compressed, relative paths, ≤ 250 MB total, ≤ 1,500 files |
| Landscape cover | `Cover Landscape 1920x1080.png` | 16:9, 1920 × 1080 |
| Portrait cover | `Cover Portrait 800x1200.png` | 2:3, 800 × 1200 |
| Square cover | `Cover Square 800x800.png` | 1:1, 800 × 800 |
| Landscape preview video | `Preview Landscape 1920x1080.mp4` | 1080p 16:9, 15-20 s, no sound, ≤ 50 MB |
| Portrait preview video | `Preview Portrait 1080x1620.mp4` | 1080p 2:3, 15-20 s, no sound, ≤ 50 MB |

The covers show only the game title (no "Play", "New", icons or logos) and contain no borders. The videos are 18.6 s, silent, open on the cover and show real Endless Run gameplay with no HUD, no cursor and no black bars.

## 2. Game page text

**Title:** OutDrift

**Short description (one line):**
A sci-fi space shooter: survive endless waves of ancient war machines, or duel a friend in split-screen.

**Description:**
Year 2390. You took an unfamiliar route through the dark and drifted into a zone where a war ended two hundred years ago. The machines that fought it were never told. Their clocks are frozen in 2187, and to them, you are the enemy.

Fly through an endless run of enemy waves, war ruins and meteor storms. Fighters, gunships and drones stay and fight until you destroy them. Grab power-ups floating in open space or knock them out of enemies: Spread, Fire Rate, Shield, Power Shot, Laser and Repair. Every fifth wave, the colossal Flagship 2187 arrives; destroy its three weak points to bring it down. Collect crystals and spend them in the Shop on permanent upgrades.

Or challenge a friend on the same keyboard: two ships, free flight, best of three rounds in a split-screen arena with homing missiles, shields and cluster bombs.

**Controls (Endless Run):**
- W A S D: fly up, down, left, right
- Space: fire
- Left Shift: boost
- P or Esc: pause

**Controls (Multiplayer, same keyboard):**
- Player 1 (green): W / S fly forward and back, A / D turn, Q / E climb and dive, F fire, G boost, Z X C abilities
- Player 2 (orange): I / K fly forward and back, J / L turn, U / O climb and dive, H fire, ; boost, B N M abilities
- P or Esc: pause

Gamepads work too (left stick to fly, RT fire, A boost, X Y B abilities, Start pause).

**Suggested category:** Shooting (also fits Space, Arcade).
**Suggested tags:** space, shooter, 3d, sci-fi, spaceship, arcade, local multiplayer, 2 player, split screen, endless, boss fight.
**Orientation:** Landscape. **Mobile:** not supported (keyboard or gamepad game); submit for desktop only.
**Age:** PEGI 12 compliant (sci-fi ship combat, no blood or gore, no real-world violence).

## 3. Requirement checklist

| Requirement | How OutDrift meets it |
|---|---|
| Works in Chrome and Edge | Standard Unity WebGL 2 build |
| Compressed build, relative paths | Brotli with decompression fallback; the OutDrift page template loads `Build/...` relatively |
| No custom fullscreen button | None; CrazyGames provides fullscreen |
| Esc reserved by browsers | P also pauses; Backspace also goes back and skips the story |
| Space and arrow keys don't scroll the page | The page template blocks page scrolling for those keys |
| No Quit button in a browser | The Quit button hides itself in WebGL builds |
| Landscape on desktop, readable at small sizes | UI scales with screen size from a 1920 × 1080 layout |
| No external links, ads or cross-promotion | None in the game |
| English | All text is English |
| Same physics at any refresh rate | Movement runs in FixedUpdate or scales with frame time |
| PEGI 12 | No blood, gore or real-world violence |
| Original content | Own code, models, UI; music (Suno) and sound effects (ElevenLabs) generated for this game; Orbitron and Rajdhani fonts under the SIL Open Font License |

## 4. How to submit

1. Build the game: open the project in Unity 6000.3.30f1 (with WebGL Build Support installed) and choose **Tools > OutDrift > Build WebGL (browser)**. The output is `Builds/WebGL`; the Console prints its size and file count.
2. Test it locally in Chrome: CrazyGames' portal has a QA tool that runs the build as it will appear on the site; use it after uploading.
3. Sign in at https://developer.crazygames.com and choose **Submit a game**.
4. Choose Unity / HTML5 and upload **all files inside** `Builds/WebGL` (keep the folder structure: `index.html`, `Build/`, `TemplateData` if present).
5. Fill in the title, descriptions, controls, category and tags from section 2; set orientation to Landscape and leave mobile off.
6. Upload the three covers and the two preview videos from this folder.
7. Run the portal's QA tool, fix anything it flags, then submit for review.
