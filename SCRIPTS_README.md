# OutDrift: Scripts Reference (version 2)

Unity 6000.3 LTS, Universal Render Pipeline, Input System.

The game is called **OutDrift**. The title shown in the game lives in one place,
`GameInfo.Title` in `Core/GameTypes.cs`.

Every script also has this information in a comment block at the top of the file.
Each script below lists:

- **Purpose**
- **Attach to**: every GameObject or prefab that uses it
- **Needs**: required components
- **Inspector**: key fields and the values the builder sets
- **Test**: how to check it works
- **Common errors**

You normally don't wire anything by hand. **Tools > OutDrift > Build Everything** creates every material, prefab and scene with all slots filled. This reference tells you what the builder did, so you can change it, explain it, or rebuild a piece by hand.

There are 55 scripts: 48 gameplay scripts and 7 editor tools. There are also two shaders: `Shaders/Crystal.shader` (crystals, with nebula reflections) and `Shaders/Weathered.shader` (procedural grime, scorch, dust, grain, panel seams, rivets and dents for metal, wrecks and rock).

---

## Tags and layers (set by Tools > OutDrift > Set Up Tags and Layers)

| Layer | # | Used by |
|---|---|---|
| Player | 6 | Player (Endless), Player 1 / Player 2 (Versus) |
| Enemy | 7 | Enemy Drone, Fighter, Kamikaze, Gunship, Enemy Boss (weak points and Hull Blocker) |
| PlayerShot | 8 | Blaster Shot, Heavy Shot, Shot Green, Shot Orange, Missile, Bomblet, Cluster Bomb |
| EnemyShot | 9 | Enemy Shot |
| Obstacle | 10 | Wrecked Cruiser, Broken Gate, Old Mine, Defense Wall, Debris Field, Crystal Rock |
| Rock | 11 | Meteor Small, Meteor Medium, Meteor Large |
| Pickup | 12 | Crystal, Crystal Cluster, Repair Kit, Power Shield / Laser / Shot / Fire Rate / Spread |

**Tag:** `Player` on Player, Player 1 and Player 2.

**Collision matrix (what touches what):**
- Player touches Enemy, EnemyShot, Obstacle, Rock and Pickup.
- PlayerShot touches Enemy, Obstacle and Rock.
- EnemyShot touches Player.
- Rock touches Player, PlayerShot, Rock and Default.
- Every other pair is off.

---

## Controls

| Action | Endless Run | Versus Player 1 (green) | Versus Player 2 (orange) | Gamepad |
|---|---|---|---|---|
| Move / steer | W A S D | W / S forward and back, A / D turn | I / K forward and back, J / L turn | Left stick / D-pad |
| Climb / dive | (not used) | Q / E | U / O | Right stick Y or LB / RB |
| Fire | Space | F | H | RT |
| Boost / dash | Left Shift | G | ; | A |
| Ability 1 / 2 / 3 | (not used) | Z / X / C | B / N / M | X / Y / B |
| Pause | P or Esc, or the button in the top right | P or Esc | P or Esc | Start |

There is no block. The first gamepad goes to Player 2 and the second to Player 1.
In Endless Run, the keyboard and any gamepad control the ship.

---

## Core (Scripts/Core)

### GameTypes.cs
- **Purpose:** the shared lists every script uses, plus `GameInfo.Title`.
  - `Team`
  - `PickupType`: Crystal, Repair, Shield, Laser, PowerShot, FireRate, Spread
  - `AbilityType`
  - `EnemyType`: Drone, Fighter, Kamikaze, Gunship
  - `UpgradeType`: Hull, Weapon, PowerUpTime
  - `DeathMode`
  - `Music`
  - `Sfx`
- **Attach to:** nothing (type definitions).
- **Common errors:** adding an `Sfx` without adding it to the AudioManager's sound list. It then plays nothing.

### CombatUtil.cs
- **Purpose:** shared helpers for "are these two teams enemies?", explosion damage in a radius, nearest-enemy search, and finding the team of a damage source.
- **Attach to:** nothing (static helper).

### ObjectPool.cs
- **Purpose:** reuses shots, enemies, meteors, pickups and effects instead of creating and destroying them. This prevents stutters.
- **Attach to:** Managers > Object Pool (EndlessRun, VersusArena). Without it, scripts fall back to `Instantiate` and `Destroy`.
- **Inspector:** `Prewarm`, a list of prefab and count pairs. For example, Endless prewarms Blaster Shot 60, Enemy Drone 15, Crystal Rock 12 and Space Rock 30.
- **Test:** play Endless. The Object Pool object fills with inactive copies and nothing is destroyed.

### PooledObject.cs
- **Purpose:** remembers which prefab a pooled object came from. It can also return the object to the pool by itself after a lifetime.
- **Attach to:** Explosion Small (2 s), Explosion Large (3 s), Hit Spark (1 s), Pickup Burst (1.2 s). The pool adds it to everything else automatically.

### Health.cs
- **Purpose:** health points for anything that can be damaged. It handles damage, healing, invulnerability after a hit, the shield, a hit flash, the death explosion and the death mode.
  - The static events `AnyDamaged` and `AnyDied` feed the score, the drops and the energy.
  - `BaseMax` remembers the prefab's own maximum, so the WaveDirector can scale enemies in later waves.
- **Attach to:**
  - Player
  - Player 1 and Player 2 (Duel Ship Green, Duel Ship Orange)
  - every enemy prefab
  - each Weak Point 1 to 3 of the Enemy Boss
  - every meteor prefab
  - the Old Mine prefab
- **Needs:** a collider on the object or a child.
- **Inspector:**

  | Object | Team | Max | Invulnerable after hit | Death mode |
  |---|---|---|---|---|
  | Player | Player1 | 100 (+20 per Health Plating level) | 1.2 s, blinks | StayActive |
  | Duel ships | Player1 / Player2 | 120 (from Duel Ship data) | 0.2 s | StayActive |
  | Drone | Enemy | 1 | 0 | ReturnToPool |
  | Fighter | Enemy | 4 | 0 | ReturnToPool |
  | Kamikaze | Enemy | 3 | 0 | ReturnToPool |
  | Gunship | Enemy | 18 | 0 | ReturnToPool |
  | Boss weak point | Enemy | 15 (+25% per boss) | 0 | Deactivate |
  | Meteor Small / Medium / Large | Neutral | 3 / 8 / 16 | 0 | ReturnToPool |
  | Old Mine | Neutral | 2 | 0 | ReturnToPool |

- **Test:** shoot a drone. It flashes, explodes and disappears in one shot.
- **Common errors:** no collider, so shots pass through. A wrong team means shots ignore it.

### TeamColor.cs
- **Purpose:** an optional helper that recolours material slots named "Team Accent" without a new material.
- **Attach to:** nothing by default. The current ships have their own green, orange and pink materials. Health calls `Apply()` after a hit flash if it is present.

### PlayerInputReader.cs
- **Purpose:** reads one player's keys or gamepad with the Input System and gives simple values: `Move`, `Depth`, `FireHeld`, `BoostHeld`, `Ability1Pressed` and so on. The actions are built in code, so there is no input asset to set up. Plugging a gamepad in or out re-assigns devices.
- **Attach to:** Player (Endless, single player ON), Player 1 (index 0) and Player 2 (index 1) in Versus.
- **Test:**
  - Versus: I J K L moves only the orange ship and W A S D only the green one.
  - Endless: Space fires (no mouse).
- **Common errors:** Input System not set as the active input handling (Edit > Project Settings > Player > Active Input Handling = Input System Package or Both).

---

## Combat (Scripts/Combat)

### Projectile.cs
- **Purpose:** a shot that flies forward and damages the first enemy it touches. Options:
  - explosion radius (missiles, bomblets)
  - homing (missiles)
  - moving with the world (enemy shots)
  - pierce: the Heavy Shot passes through every enemy in its path, hitting each once
- **Attach to:**

  | Prefab | Speed | Damage | Notes |
  |---|---|---|---|
  | Blaster Shot | 120 | 1 | cyan |
  | Heavy Shot | 130 | 40 | pierce, the Power Shot power-up |
  | Shot Green / Shot Orange | 110 | 4 | Versus |
  | Enemy Shot | 45 | 10 | moves with the world |
  | Missile | 55 | 8 | homing, 3 m blast |
  | Bomblet | 35 | 8 | 4 m blast |

- **Needs:** kinematic Rigidbody and a trigger SphereCollider. Layer PlayerShot or EnemyShot.
- **Common errors:** a shot on the Default layer hits nothing (the collision matrix).

### WeaponSystem.cs
- **Purpose:** fires while Fire is held. Every shot flies at the crosshair, the aim point straight ahead of the nose.
  - **Endless Run** starts weak and grows with power-ups:
    - Fire Rate levels: 2.5, 4, 5.5 and 7 shots a second.
    - Spread levels: 1, 3 and 5 shots in a 5° fan.
    - Power Shot: 10 s of Heavy Shots.
  - **Versus** uses a fixed 5 shots a second at 4 damage (`ConfigureFixed`). In Versus, `AimDistance` follows the distance to the opponent.
- **Attach to:** Player, Duel Ship Green, Duel Ship Orange.
- **Inspector:** Shot Prefab (Blaster Shot / Shot Green / Shot Orange), Power Shot Prefab (Heavy Shot, Endless only), Muzzle (the model's Muzzle Nose), Aim Distance 60.
- **Test:**
  - Hold F: a single slow shot.
  - Grab a Fire Rate pod: the HUD RATE pip lights up and shots come faster.
- **Common errors:** an empty Muzzle, so shots start at the ship's centre (they still fly to the crosshair).

### LootDrop.cs
- **Purpose:** what an enemy or meteor leaves when the player destroys it: crystals (sometimes a Crystal Cluster worth 5) and, by chance, a power-up chosen by weight. Repair Kits become up to 3 times more likely when health is low.
- **Attach to:**

  | Prefab | Crystal chance | Crystals | Power-up chance | Cluster |
  |---|---|---|---|---|
  | Enemy Drone | 25% | 1 | 4% | no |
  | Enemy Fighter | 50% | 1-2 | 30% | no |
  | Enemy Kamikaze | 60% | 2 | 10% | no |
  | Enemy Gunship | 100% | 3-4 | 100% | 30% |
  | Meteor Medium | 50% | 1-2 | none | no |
  | Meteor Large | 50% | 1-2 | none | 50% |

  Power-up weights: Fire Rate 30, Spread 22, Repair 20, Shield 18, Power Shot 14, Laser 10.
- **Test:** destroy a gunship. A glowing power pod and crystals drop where it died.

### DamageOnContact.cs
- **Purpose:** hurts a ship that touches this object, with a cooldown. Kamikazes and drones destroy themselves on contact.
- **Attach to:**

  | Object | Damage |
  |---|---|
  | Wrecked Cruiser | 30 |
  | Broken Gate | 25 |
  | Defense Wall (also its lasers) | 25 |
  | Old Mine (explodes) | 20 |
  | Debris Field | 20 |
  | Crystal Rock | 20 |
  | Meteor Small / Medium / Large | 5 / 10 / 15 |
  | Drone | 10 |
  | Fighter | 20 |
  | Kamikaze | 30 |
  | Gunship | 30 |
  | Boss Hull Blocker | 40 |

- **Needs:** a collider. Triggers for obstacles and enemies; solid for meteors, so they bounce.

---

## Player (Scripts/Player)

### EndlessShipController.cs
- **Purpose:** steers the Endless ship inside a 24 x 14 m flight box with W A S D. Left Shift (the throttle) boosts the world speed ×1.5; Space fires. Keyboard or gamepad only, no mouse. There is no fuel: flying is unlimited. The model banks and pitches as it moves.
- **Attach to:** Player.
- **Needs:** kinematic Rigidbody, SphereCollider (radius 1.4), PlayerInputReader, Health, WeaponSystem, AbilityEffects. Tag Player, layer Player.

### CameraFollow.cs
- **Purpose:** the chase camera, locked 13 m behind and 3.6 m above the ship: it follows all of its movement, leans a little into turns, widens the view as speed rises, and shakes on hits.
- **Attach to:** Main Camera (EndlessRun). Slot: Target = Player.

---

## Abilities (Scripts/Abilities)

### AbilityEffects.cs
- **Purpose:** makes abilities happen.
  - Endless Run: the Shield pod starts the shield and the Laser pod starts the twin lasers. Picking up another one refreshes the timer. The Power Cells upgrade sets `DurationMultiplier`. `ShieldTimeLeft` and `LaserTimeLeft` feed the HUD.
  - Versus: Homing Missiles, Shield and Cluster Bomb, paid for with energy.
- **Attach to:** Player, Duel Ship Green, Duel Ship Orange.
- **Needs:** a Shield Bubble child and Laser Left / Laser Right LineRenderer children (the builder adds these).

### AbilityInfo.cs
- Display names and colours for abilities (used by the Duel HUD). Static.

### ClusterBomb.cs, DroneBot.cs, Mine.cs
- The Cluster Bomb splits into bomblets (the Versus ultimate). DroneBot and Mine are kept for later modes and aren't used by the current design.
- **Attach to:** the Cluster Bomb, Hunter Drone, Wingman Bot and Mine prefabs (Prefabs/Abilities).

---

## Enemies (Scripts/Enemies)

### EnemyAI.cs
- **Purpose:** how the four normal enemies behave.
  - Enemies that **engage** take a spot 40-65 m ahead and stay in the fight until destroyed: they keep moving between new spots around you, face you and shoot (aimed with a little scatter, so moving dodges). They never fly away.
  - **Drone:** most of a formation sweeps through and fires once; 2-3 per group (chosen by the WaveDirector) stay and engage. Two hits kill one.
  - **Fighter** always engages and fires aimed pairs about every 1.4 s.
  - **Kamikaze** stops 80 m ahead, flashes amber for 1 s (the warning), then dives.
  - **Gunship** always engages from 70-85 m and fires a 5-shot fan about every 2.4 s.
- **Attach to:** Enemy Drone, Enemy Fighter, Enemy Kamikaze, Enemy Gunship.
- **Needs:** Health (Enemy), a trigger collider, kinematic Rigidbody, LootDrop, DamageOnContact. Layer Enemy.

### BossController.cs
- **Purpose:** the boss (every 5th wave). It flies in and holds 55 m ahead, swaying. It fires 5-shot spreads and launches drones. It is defeated when all three glowing red weak points are destroyed: the hangar mouth and the two front turrets.
- **Attach to:** Enemy Boss (its model is scaled ×1.3).
- **Needs:** kinematic Rigidbody. Each Weak Point has Health and a trigger sphere. The Hull Blocker child is on the Enemy layer, so ramming hurts but shots pass through to the weak points.
- **Test:** wave 5. The boss bar appears; hit the red glows until the bar empties. You get 20 crystals, a cluster and 2 power-ups.

---

## World (Scripts/World)

### WaveDirector.cs
- **Purpose:** runs the Endless Run like a classic shooter: enemy wave → short breather → designed obstacle layout → next wave. Every 5th wave is the boss.
  - **Free pickups:** every 9-15 s a power-up or repair kit floats in safe open space (often with a short crystal trail), so it can be grabbed without killing enemies; repair kits are likelier below half health.
  - **Health kits:** while the player is below full health, a health kit (Repair Kit prefab, +35) appears in safe space every 12-18 s.
  - **Waves 1 to 9:**
    Waves arrive in stages, and a wave ends only when every enemy in it is gone. At most 7 enemies fight at once; later groups wait for room.
    1. two drone groups
    2. two drone lines, then a fighter pair
    3. drone V, three fighters, another drone V
    4. kamikazes, a drone line, fighters, more kamikazes
    6. gunship, drone V, fighters
    7. four fighters, kamikazes, drone V
    8. three drone Vs, then three fighters
    9. two gunships, fighters, kamikazes, drone V

    After wave 10 the list repeats with one more enemy per group and +35% enemy health.
  - **Layouts** (each shown once before any repeats):
    - Cruiser Crossing
    - Gate Run
    - Minefield
    - Wall Breach
    - Debris Belt
    - Meteor Shower
    - Crystal Canyon
  - **Crystals:** every 2.5 to 4 s a trail of 4 to 6 crystals (15% of the time a cluster) appears in open space. It is never placed during a layout or within 7 m of an obstacle, meteor or enemy, so crystals are collected without risk. Meteors keep their crystal growths only as decoration.
  - **Meanwhile:** meteors drift through the lane every 2.5 to 4.5 s, and crystal rocks and small space rocks float past outside the flight box as scenery.
- **Attach to:** Managers > Wave Director (EndlessRun).
- **Inspector:** every enemy, obstacle, meteor, pickup and scenery prefab, plus Spawn Z 260, Boss Every 5 and Health Growth Per Cycle 0.35.
- **Events:** `WaveStarted`, `BossSpawned`, `BossDefeated` (the GameManager listens).

### CourseMover.cs
- **Purpose:** moves an object toward the player at the world speed (this is what makes the ship appear to fly forward), then recycles it once it is behind the camera.
- **Attach to:** every obstacle, meteor, pickup, Crystal Rock and Space Rock prefab. Space Rocks move at 0.85× for a little depth.

### Obstacle.cs
- **Purpose:** gets a pooled obstacle ready when reused. Mirroring is off, because layouts are planned.
- **Attach to:** Wrecked Cruiser, Broken Gate, Old Mine, Defense Wall, Debris Field.

### LaserFence.cs
- **Purpose:** the four lasers across the Defense Wall gap switch on and off together (1.6 s on, 1.6 s off) and flicker for 0.5 s before switching on.
- **Attach to:** Defense Wall. Slots: Beams = Laser 1 to 4, plus the beam light.

### Pickup.cs
- **Purpose:** every collectable. It spins and bobs, and applies its effect on touch.

  | Prefab | Effect |
  |---|---|
  | Crystal | +1 crystal |
  | Crystal Cluster | +5 crystals |
  | Repair Kit | +35 health |
  | Power Shield | 8 s shield |
  | Power Laser | 40 s twin lasers (4 s in Versus) |
  | Power Shot | 10 s Heavy Shots |
  | Power Fire Rate | +1 rate level |
  | Power Spread | +1 spread level |

  A short message appears under the crosshair (for example "SPREAD UP").
- **Attach to:** the 8 prefabs above (Prefabs/Pickups). Each power pod has its own model with its own hologram icon, so they can be told apart by shape as well as colour: Fire Rate yellow lightning bolt, Laser magenta beam, Shield lavender shield, Power Shot white bullet, Spread cyan arrows.

### PickupGlow.cs
- **Purpose:** makes pickups easy to spot from far away. A soft additive halo always faces the camera, and the halo and the pickup's point light pulse together (each pickup at its own phase).
- **Attach to:** every pickup prefab root (Prefabs/Pickups). The builder adds a child quad "Halo" (additive material in the pickup's glow colour) and a child Light "Glow" (range 12, intensity 5).
- **Inspector:** Halo = the Halo child, Glow Light = the Glow child, Halo Size about 2.6x the pickup radius, Pulse Speed 3, Pulse Amount 0.25.

### SpaceDust.cs
- **Purpose:** layered space dust. URP has no volumetric fog, so faint, camera-facing cloud sheets tinted by the nebula drift past at world speed, fading near the camera and into the fog far away. The dust thickens in Cruiser Crossing, Debris Belt and Crystal Canyon (reads `WaveDirector.CurrentLayout`).
- **Attach to:** Atmosphere > Space Dust (EndlessRun in Lane mode, VersusArena in Shell mode, a ring around the arena).
- **Inspector:** Cloud Material = Dust Cloud, Count 28 (34 in the arena), Thin Alpha 0.10, Thick Alpha 0.24, Near Fade 22.

### LightShaft.cs
- **Purpose:** a faint ray of starlight past the wrecked cruiser. The long side follows the sun's direction and the quad turns around it to face the camera; it fades when seen end-on.
- **Attach to:** Wrecked Cruiser > Light Shafts > Light Shaft 1–3 (additive Light Shaft material).

### ProbeRefresher.cs
- **Purpose:** keeps a realtime reflection probe fresh without rendering it every frame: it follows the camera and re-renders every 1.5 s, one face at a time (interval 0 = once at the start).
- **Attach to:** Atmosphere > Reflection Probe (EndlessRun follows the camera; VersusArena renders once at the arena centre).

### SpeedBlur.cs
- **Purpose:** scales URP motion blur (camera and objects) with world speed and Boost, so passing meteors and wrecks smear. The player ship stays sharp because the camera follows it; the HUD is never blurred.
- **Attach to:** the Post Processing volume in EndlessRun. Inspector: Speed Range 20–60, intensity 0.03–0.15, Boost Extra 0.08.

### SpaceRock.cs
- **Purpose:** a meteor with real physics. Meteors bump each other, and a ship that rams one knocks it away with a spin. A Large meteor shot apart splits into 3 Small ones. `Push()` adds drift (used by Meteor Shower).
- **Attach to:** Meteor Small, Meteor Medium, Meteor Large.
- **Needs:** a non-kinematic Rigidbody (mass 15 / 60 / 200, no gravity), a solid SphereCollider, Health, DamageOnContact, CourseMover. Layer Rock.

### Rotator.cs
- **Purpose:** slow spin with an optional hover (bob).
- **Attach to:** Menu Ship > Turntable (MainMenu: 7° sway, 0.12 m hover at the reference angle), Crystal Rock, Space Rock.

---

## Managers (Scripts/Managers)

### GameManager.cs
- **Purpose:** runs a run:
  - story intro (only after pressing Start on the menu)
  - 3-2-1 countdown and "SURVIVE"
  - world speed rising from 28 to 55 m/s over 5 minutes
  - distance and score
  - wave banners ("WAVE n"; boss waves add "· FLAGSHIP 2187") and boss music
  - pause (Esc or the HUD button)
  - one life, then the results
  - Shop upgrades applied at the start: Hull +20 per level, Weapon start rate level, Power Cells +25% duration per level
- **Attach to:** Managers > Game Manager (EndlessRun).

### AudioManager.cs
- **Purpose:** plays every sound by name (`Sfx`) and cross-fades music (`Music`).
- **Attach to:** Managers > Audio Manager in all three scenes.

### SaveData.cs
- Static: banked crystals, best score and distance, upgrade levels (PlayerPrefs).

---

## UI (Scripts/UI)

### EndlessHUD.cs
- **Purpose:** the Endless screen, kept to four quiet corners:
  - top left: HEALTH in 10 slanted cyan segments (pulses rose when low), and SHIELD as five blocks that empty as the shield runs out, with the seconds left
  - top centre: the wave number
  - top right: crystals and the pause button
  - bottom left: weapon name in rose (kept on one line, so SPREAD BLASTER fits), a drawn icon of the ammunition in the shots' own colour (one cyan bolt for Blaster, three fanned bolts for Spread Blaster, a big pink shot for Power Shot, twin magenta beams for Laser), round RATE and SPREAD pips, and the power-up timer
  - a faint cyan frame round the screen with rose corner brackets, in the main menu's style

  It also draws the crosshair (where shots land), the pickup message, the boss health bar (labelled FLAGSHIP 2187), the countdown, a soft damage flash, and the Pause and Results panels. There is no hint line at the bottom. It hides during the story.
- **Attach to:** UI > HUD Canvas (EndlessRun).

### StoryIntro.cs
- **Purpose:** the opening "transmission". The year fades in inside a glowing cyan bracket. The story then types out line by line (32 letters a second) with a glowing cyan cursor, and finished lines stay on screen with thin dividers between them. After five lines, older lines slide up and fade. "TRANSMISSION IN PROGRESS..." labels and sound-wave bars frame the screen and react while text types.
  - **SPACE** (or Enter / gamepad A) finishes the line being typed, or moves to the next line.
  - **Esc** (or gamepad Start) skips the whole story.
  - The year and lines can be edited in the Inspector.
- **Attach to:** UI > Story Canvas (EndlessRun).

### MenuButtonFX.cs
- **Purpose:** the button look. While a button is selected or hovered its frame swaps to the selected sprite: rose-pink, with a pointer line and glowing dot on the left (the main menu look, used on every panel too). Hovering also selects the button, so only one is ever highlighted.
- **Attach to:** Start, Multiplayer, Shop, Controls and Quit (MainMenu), and every panel button: Buy, Back, and the Pause and Results buttons in both modes.

### MenuStreaks.cs
- **Purpose:** shooting-star streaks that fly down-left across the right side of the menu at random speeds and lengths.
- **Attach to:** UI > Menu Canvas > Streaks (MainMenu).

### MenuController.cs
- **Purpose:** the Main Menu buttons: Start (the story, then Endless Run), Multiplayer (Versus Arena), Shop, Controls, Quit.
- **Attach to:** UI > Menu Canvas (MainMenu).

### UpgradeShop.cs
- **Purpose:** the Shop panel. Three upgrades with 3 levels each:
  - Health Plating (+20 health per level): 50 / 100 / 200 crystals
  - Weapon Core: 60 / 120 / 240
  - Power Cells (shields, lasers and power shots last 25% longer per level): 40 / 80 / 160

  The Shop fills the whole screen: one card per upgrade with its level as text and as three pips, the price and a Buy button, and the crystal bank in the corner.
- **Attach to:** UI > Menu Canvas > Shop Panel.

### DuelHUD.cs
- **Purpose:** the Versus overlay. Each half shows a rival marker (a diamond over the rival with the distance, or an arrow at the screen edge when they are out of view) and:
  - the player's hull in their colour
  - the energy bar with marks at 30 and 60
  - the three abilities, lit up when affordable
  - the boost bar
  - their own crosshair, drawn through their own camera

  The centre shows the timer, the round pips and the countdown.
- **Attach to:** UI > Duel HUD Canvas (VersusArena).

---

## Versus (Scripts/Versus and Scripts/Data)

### ShipData.cs
- The stats for the Duel Ship asset, which both players use: hull 120, speed 20, 5 shots a second at 4 damage.
- Abilities: Homing Missiles 30, Shield 60, Cluster Bomb 100.

### DuelShipController.cs
- **Purpose:** flies a duel ship freely, like a plane. Nothing is locked onto the opponent:
  - forward (W / I) flies along the nose, which is how you close in; back (S / K) brakes and reverses slowly
  - left / right (A D / J L) turn the ship at 120°/s; Q E / U O climb and dive
  - shots go where the nose points; a light aim assist bends them onto the rival when they are within 7° of the crosshair
  - each round starts facing the rival; the only movement rule is a 10 m minimum so the ships don't overlap
  - boost is a dash with a moment of invulnerability; abilities spend energy
- **Attach to:** Player 1 (Duel Ship Green) and Player 2 (Duel Ship Orange).

### DuelCamera.cs
- **Purpose:** each player's own chase camera (one half of the split screen), behind their ship and turning with it. It is not locked onto the opponent.
- **Attach to:** Player 1 Camera (left half) and Player 2 Camera (right half).

### DuelManager.cs
- **Purpose:** best of 3 rounds, 90 s each, with 15 s of sudden death on a tie. The loser of a round starts the next with 25 energy. The results offer Rematch or Main Menu.
- **Attach to:** Managers > Duel Manager (VersusArena).

### EnergyMeter.cs
- Energy from 0 to 100: +8 per hit you land, +0.4 per hull point you lose, +15 per arena crystal.
- **Attach to:** both duel ships.

### ArenaPickupSpawner.cs
- Puts up to 3 crystals into the arena every 8 s during a round.
- **Attach to:** Managers > Arena Pickups (VersusArena).

---

## Editor tools (Scripts/Editor, never included in a build)

### ProjectSetupTool.cs
- Creates the tags and layers and the collision matrix. Menu: **Tools > OutDrift > Set Up Tags and Layers**.

### OutDriftBuilder.cs (part 1)
- Builds materials (the palette, the Crystal Glass shader material and the power-pod cores), model imports, every prefab, and the Duel Ship data.
- Removes version 1 assets that are no longer used: old ships, the fuel and ammo pickups, ship select, zones and the hangar.
- Menu: **Tools > OutDrift > Build Everything**.

### OutDriftWebBuild.cs
- **Tools > OutDrift > Build WebGL (browser)**: builds the browser version into `Builds/WebGL` with the OutDrift page template (fills the frame, relative paths, loading bar, Space and arrows never scroll the page), Brotli compression (plain `.br` files for CrazyGames), and IL2CPP optimised for size. Needs the WebGL Build Support module.
- **Tools > OutDrift > Build WebGL (itch.io)**: the same build into `Builds/WebGL-itch` with the decompression fallback on, so it runs on hosts that do not send Content-Encoding headers, such as itch.io.

### StartFromMainMenu.cs
- Makes Play in the editor always start from the Main Menu, whichever scene is open; Unity returns to your scene when you stop. Toggle with **Tools > OutDrift > Play From Main Menu**.

### OutDriftUiArt.cs (part 3)
- Draws the UI sprites in code into `Assets/_Project/UI/Generated`: Menu Rail (the full-height main-menu column with stepped rails), Panel Frame, Button Frame, Button Selected, Glow Line, Grid, Streak and Soft Dot. It also creates the TextMesh Pro assets for Orbitron (titles, buttons) and Rajdhani (labels).

### OutDriftVisuals.cs (part 4)
- The visual upgrade, applied by Build Everything: Weathered materials (presets for rock, stone, enemy armour, clean metal, wrecks and scorch), clear coat on the three player ship skins (Complex Lit), soft shadows and ambient occlusion on both render pipelines (the browser build uses the Mobile one), low warm starlight with a cool nebula fill, bloom threshold 1.1, motion blur, brighter sky exposure, space dust, light shafts and reflection probes. Set `VisualUpgrade = false` to build the original look.

### OutDriftSceneBuilder.cs (part 2)
- Builds the MainMenu, EndlessRun and VersusArena scenes: lighting, skybox, fog, post-processing, every menu, the HUD and the story screen. It also fills the build settings.
