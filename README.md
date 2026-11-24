# Pogo stick racer

A 2D platformer made in Unity 6 where you race AI bots across a seaport on a pogo stick. Bouncing is timing-based: hit Space the moment you land to keep your combo and speed up, or miss the window and lose momentum. Build enough combo and you can launch into flips, but land at a bad angle and you wipe out.

Each round you have to reach a trick score before you're allowed to extract at the helicopter, and if a bot gets there first the round restarts. There are five rounds, and each one adds something: more bots, gun pickups, moving platforms, and finally a time limit.

## Controls

| | |
|---|---|
| Lean / steer / spin in the air | A, D or arrow keys |
| Bounce (time it as you land) | Space |
| Charged high jump | hold S, release to launch |
| Shoot (when holding a gun) | W |

A flip only unlocks at combo 3+. Land within 45° of upright to score it.

## Running it

Open the project in **Unity 6000.3.10f1** (or a later Unity 6 release) and play `Assets/Scenes/Scenes/SampleScene.unity`.

## How it's put together

All gameplay code is in `Assets/Scripts`.

**Movement** (`PlayerControl.cs`). Physics-based pogo movement on a `Rigidbody2D`. The core is a landing timestamp compared against a short "perfect" window (0.15s in the scene), with an input buffer so a press slightly before landing still counts. Perfect bounces add combo and horizontal speed. Misses apply friction and drop combo by 3. On top of that: extra gravity while airborne so jumps feel snappy rather than floaty, a charge-based S jump, and flip tracking that adds up rotation in the air and checks the landing angle.

**Bots** (`AIControl.cs`, `PathNode.cs`). Bots use the exact same `PlayerControl` as the player. Instead of reading the keyboard, `AIControl` writes into its `Inject*` input fields. The level has hand-placed `PathNode` markers saying which way to lean and whether to use a normal bounce or a charged jump at each landing spot. The bot advances through them as it passes them. To make bots beatable, they deliberately miss a percentage of jumps and add timing jitter. If a bot stops making progress for a few seconds, it steps back a node and retries.

**Rounds** (`RoundManager.cs`, `RoundUI.cs`). Each round is a serialised `RoundConfig` set up in the inspector: number of bots, guns on or off, moving platforms, scoring by perfect bounces or flips, score target and time limit. `RoundManager` resets every entity between rounds and handles the win/lose sequences. The UI is IMGUI: the briefing screen, HUD, a race progress bar for each racer, combo and ammo display, and floating "+2 FLIPS!" popups.

**Combat and death** (`Gun.cs`, `WeaponHolder.cs`, `Health.cs`, `RagdollController.cs`, `RespawnController.cs`). Guns are hitscan with auto-aim at the nearest racer. Bots get some aim jitter. On death the character's sprites are cloned into a physics ragdoll, the pogo stick gets flung off separately, and the player respawns at their last checkpoint (`Waypoint.cs`). The respawn nudges them out of any terrain they'd otherwise get stuck in.

**Level** (`MovingPlatform.cs`, `VerticalPlatform.cs`, `HazardZone.cs`, `WaterZone.cs`). The level pieces are kinematic platforms moved in `FixedUpdate` so riders don't jitter, damage-over-time hazard zones, and water that kills on contact.

## Assets

- [Free Seaport Tileset 32x32](https://craftpix.net/freebies/free-seaport-tileset-32x32-pixel-art-for-platformer/), [Free Scrolling City Backgrounds](https://craftpix.net/freebies/free-scrolling-city-backgrounds-pixel-art/) and [Free Drones Pack](https://craftpix.net/freebies/free-drones-pack-pixel-art/) by CraftPix ([license](https://craftpix.net/file-licenses/))
- Gun sprite from [Guns Asset Pack](https://arcadeisland.itch.io/guns-asset-pack-v1) by Arcade Island
- [Springboard sound effect](https://pixabay.com/sound-effects/film-special-effects-springboard-c-92440/) from Pixabay
