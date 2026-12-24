# Mob Control "Bridge Rush" V1 playable: build steps and parameters

A playable ad for Mob Control, made in **Unity 2022.3.20f1** with **Luna (Unity Playworks) 6.1.1**.
The player holds to fire a crowd from a cannon, drags to aim it through multiplier gates, and breaks
two enemy towers (500 and 600 HP). Round 3 is a giant boss (1000 HP): the first tap there opens the store.

This file has three parts:

1. [Build steps](#build-steps): open, play, build and export the ad.
2. [Quick guide](#quick-guide-the-settings-people-change-most): the settings people change most, in plain words.
3. [Full reference](#full-reference-values-the-scene-uses): every setting in the game, with the value the scene uses.

## What's in the project

| Folder / file | What it is |
|---|---|
| `Assets/CrowdCannon/Scenes/CrowdCannon.unity` | The only scene. Open it to play or build. |
| `Assets/CrowdCannon/Scripts/` | Game code (runs in the ad). |
| `Assets/CrowdCannon/Editor/` | Editor tools: scene builder, self-test, recorder, this README's generator. Not in the ad. |
| `Assets/CrowdCannon/Audio/` | Sound effects (generated, see `Tools/`). |
| `Assets/voodoo_anim/`, `Assets/TirgamesAssets/` | The game's models, animations and textures. |
| `Tools/` | Python scripts: boss roar sound, gameplay video, single-file HTML. |
| `luna.json`, `Packages/manifest.json` | Luna settings, and where the Luna plugin is loaded from. |
| `CROWD_README.md` | Longer notes: how it plays, the look, fixes, smoothness, screen shapes. |
| `PARAMETERS.md` | This file. |

## Build steps

### 1. Open and play in Unity

1. Install **Unity 2022.3.20f1** (Unity Hub > Installs). Other versions are not tested.
2. Install the **Luna (Unity Playworks) plugin 6.1.1**. The project loads it from
   `~/Desktop/LUNA/6.1.1/scripts` (see `Packages/manifest.json`). If yours is somewhere else, change
   that path. Luna 6.4.0 is built for Unity 6 and crashes on 2022.3, so use 6.1.1.
3. Open the project folder in Unity Hub, open `Assets/CrowdCannon/Scenes/CrowdCannon.unity`.
4. Set the Game view to a portrait size (for example 1080x1920) and press **Play**.
   Hold to fire, drag to aim, let go with a full meter to launch a Champion.
5. Optional: **Crowd Cannon > Run Self-Test** plays the whole game with a fake finger and checks
   about 90 things (rounds, gates, store calls, sound, screen shapes). It should end with ALL PASSED.

### 2. Build the ad with Luna

1. **Tools > Unity Playworks Plugin** opens the Luna window. Sign in on its **Account** tab.
2. **Build Develop** (bottom left) makes a local test build and serves it at http://localhost:8000.
3. **Build & upload > Upload to Creative Library**: pick the application (**Mob Control**) and the
   concept (**MobControl_V1_BridgeRush**), then **Build & upload**.

### 3. Make the 4 redirections and the network files (Luna Playground)

1. In [Luna Playground](https://playground.lunalabs.io), open the Mob Control app and check its
   **App Store URLs** (the links below).
2. In the uploaded concept, make 4 creatives and set **Ad flow > Store redirection** to 0, 1, 2 and 3.
   Name them `V1_R0_CTA_only`, `V1_R1_end_of_round_1`, `V1_R2_win_or_fail`, `V1_R3_after_40s`.
3. Download each creative for **Unity Ads** (the free plan's only network) and save it as
   `Deliverables/3_Exports/V1/<redirection folder>/V1_R<n>_<name>_unityads.html`.
4. Make the other 8 networks from those files: `python3 Tools/make_network_exports.py --all Deliverables/3_Exports/V1`.
   It keeps the game and swaps only the network code at the end of the page (see "The 9 network files" below).
   With a paid Luna plan you can instead tick every network in Playground's Download dialog.
5. Check the sizes (5 MB limit; Meta has used 2 MB) and test the AppLovin file at
   https://p.applov.in/playablePreview?create=1.

Store links (built into the game, and editable per creative in Playground):

- iOS: `https://apps.apple.com/pk/app/mob-control/id1562817072`
- Android: `https://play.google.com/store/apps/details?id=com.vincentb.MobControl`

In a Luna preview the store button only logs a "Click on CTA" event: it does not open the store.
The store opens in the network files.

### The 9 network files

`Tools/make_network_exports.py` writes these next to each Unity Ads file and prints every size:

| Network | File | Store call | Start / end |
|---|---|---|---|
| Unity Ads | `_unityads.html` (Luna's own) | `mraid.open` | waits for MRAID viewable |
| AppLovin | `_applovin.html` | `mraid.open` | waits for MRAID viewable |
| ironSource | `_ironsource.html` (with the `mraid.js` tag) | `mraid.open` | waits for MRAID viewable |
| Moloco | `_moloco.html` | `mraid.open` | waits for MRAID viewable |
| Snapchat | `_snapchat.html` | `mraid.open` | waits for MRAID viewable |
| Meta | `_meta.html` (under 2 MB) | `FbPlayableAd.onCTAClick()` | starts at once |
| Google | `_google.zip`: `index.html` with `ad.orientation` and `exitapi.js` | `ExitApi.exit()` | starts at once, no localStorage |
| TikTok | `_tiktok.zip`: `index.html` + `config.json` (orientation 0), TikTok Playable SDK | `window.openAppStore()` | starts at once |
| Mintegral | `_mintegral.zip`: `<name>/<name>.html`, one shared name | `window.install()` | `gameReady`, `gameEnd`, exposes `gameStart` / `gameClose` |

Luna's debug-only helpers (remote console, Spector, startup profiler), which hold outside links, are removed
from the 8 made files. Each file was opened in a browser with that network's API stubbed: the game starts,
and a tap on the CTA calls the network's own store function, with no errors and no network requests.

### 4. Other builds

| What | How |
|---|---|
| A one-file HTML to play in any browser (not the ad) | Close Unity, run `Unity -batchmode -buildTarget WebGL -projectPath . -executeMethod CrowdCannon.EditorTools.CrowdTestBuild.BuildWebGL` with `CROWD_TEST_BUILD_DIR=Builds/WebGL`, then `python3 Tools/make_single_html.py`. Writes `Builds/MobControl.html`. |
| The 20 to 30 s gameplay video | `Unity -batchmode -projectPath . -executeMethod CrowdCannon.EditorTools.CrowdRecorder.RunBatch` with `CROWD_REC_DIR`, `CROWD_REC_FFMPEG`, `CROWD_REC_SEEDS` set, then `python3 Tools/make_recording.py <take folder> out.mp4 --cut 16.8-21.8 --end 34.6 --ffmpeg <ffmpeg>`. See CROWD_README.md. |
| The boss roar sound | Edit the numbers at the top of `Tools/make_boss_roar.py`, run `python3 Tools/make_boss_roar.py`. |
| This README's tables | **Crowd Cannon > Write Parameters README**, or `-executeMethod CrowdCannon.EditorTools.CrowdParamsDoc.RunBatch`. |

## Important: where to change a setting

There are two ways, and the difference matters:

- **In the Inspector** (select the object, change the value, save the scene). Quick, and right for
  trying things. But **Crowd Cannon > Rebuild Scene remakes the whole scene from code** and
  throws those changes away.
- **In the scene builder code** (`Assets/CrowdCannon/Editor/CrowdSceneBuilder*.cs`), then
  **Crowd Cannon > Rebuild Scene**. This is permanent. Round layouts (gates, crates, towers) are in
  `CrowdSceneBuilder.Stages.cs`; the cannon, crowds and camera in `CrowdSceneBuilder.Game.cs`;
  tower and boss looks in `CrowdSceneBuilder.Look.cs`.

The four **Luna Playground** settings below can also be changed per creative without a new build.

## Settings in Luna Playground (no rebuild)

All four are on **Crowd Game**, in Playground's **Ad flow** section.

| Playground label | Setting | Value | Meaning |
|---|---|---|---|
| Store redirection | `storeRedirect` | 2 | When the ad sends the player to the store (see the next table). |
| Long play: seconds before the CTA | `longPlaySeconds` | 40 | Only for redirection 3: seconds after the playable starts. |
| App Store link (iOS) | `iosStoreUrl` | the iOS link above | Where iPhone and iPad players go. |
| Google Play link (Android) | `androidStoreUrl` | the Android link above | Where Android players go. |

### The 4 store redirections (the brief's 4 exports)

| Value | Name | What happens |
|---|---|---|
| 0 | CTA on the first tap | The playable waits for the first tap. That tap, anywhere, opens the store and shows the end card at once. Nothing is played. |
| 1 | After round 1 | Round 1 is played. When it is won the bridge rolls on, and on the way to round 2 the store opens and the end card shows. Round 2 rolls into view behind it but is not played. A loss shows the fail popup (below). |
| 2 | Entering round 3 (base) | Rounds 1 and 2 are played; each one won rolls on to the next. Arriving on round 3 opens the store and shows the end card at once: the boss is shown landing behind it, but round 3 is not played. A loss in round 1 or 2 shows the fail popup (below). |
| 3 | After 40 s | Every round is played. At 40 s after the playable starts (`longPlaySeconds`), in whatever round or even mid-roll, the store opens and the end card shows. Play stops. A loss before then shows the fail popup (below). |

Every CTA uses the same end card (the same INSTALL button, and a tap anywhere on it opens the store again).
Only its line changes with the moment: "TAKE DOWN EVERY TOWER!" (0), "NEXT TOWER IS WAITING!" (1),
"BEAT THE GIANT BOSS!" (2), "YOU'RE ON A ROLL!" (3).

**A lost round (redirections 1, 2 and 3):** play stops there (no roll to the next round, no retry) and the
same end card shows as a fail popup, with "SO CLOSE! PLAY THE FULL GAME" (`failTagline`) and the DOWNLOAD
button. The store opens only when the player taps DOWNLOAD or the popup, because ad networks (Mintegral,
Unity Ads) reject redirects without a tap. `endAdOnLoss` on Crowd Game (on by default) switches this; off
brings back the old flow (losses roll on in 1 and 2, retry in 3). Redirection 0 has no play, so no loss.

## Quick guide: the settings people change most

### Difficulty, per round

| Setting | Round 1 | Round 2 | Round 3 (boss) | Where |
|---|---|---|---|---|
| Tower HP | 500 | 600 | 1000 | `EnemyTower.maxHp` |
| Enemies fired per second at the start | 1.6 | 1.2 | 2 | `EnemyTower.shotsPerSecond` |
| ... added every second | 0.08 | 0.05 | 0.1 | `EnemyTower.rampPerSecond` |
| ... up to | 3 | 2.4 | 4 | `EnemyTower.maxShotsPerSecond` |
| Enemy squad size (first squad) | 5 | 4 | 10 | `EnemyTower.squadSize` |
| Squad grows by | 2 | 2 | 3 | `EnemyTower.squadGrowth` |
| First squad after (s) | 4 | 5 | 3 | `EnemyTower.squadFirst` |
| Squad every (s) | 5 | 5 | 4.5 | `EnemyTower.squadEvery` |

In the default flow (redirection 2) the boss is not played: arriving on round 3 opens the store. Its
fire settings are only used by redirection 3.

| Setting | Value | Where |
|---|---|---|
| Enemies that may reach the cannon before the round is lost | 6 | `CrowdGame.breachesToLose` |
| Damage of one blue unit to a tower | 1 | `Crowd.damagePerUnit` on Player Crowd |
| Damage of one red unit to the cannon's base | 10 | `Crowd.damagePerUnit` on Enemy Crowd |
| Blue unit speed / red unit speed | 7 / 3.8 | `Crowd.speed` |
| Most blue units at once (gates stop copying at this) | 500 | `Crowd.maxUnits` on Player Crowd |

### Cannon and Champion

| Setting | Value | Where |
|---|---|---|
| Shots per second: single cannon, twin cannon | 4.5, 4 | `Cannon.tierFireRate` |
| Units per shot: single, twin | 1, 2 | `Cannon.tierUnitsPerShot` |
| Shots that fill the Champion meter (0 = no Champion) | 24 | `Cannon.shotsToCharge` |
| Champion damage to a tower | 25 | `Champion.towerDamage` |
| Enemies a Champion knocks out before it falls | 30 | `Champion.hitPoints` |
| Gates copy Champions / copy enemies | on / on | `CrowdGame.gatesMultiplyChampions`, `gatesMultiplyEnemies` |
| How far the cannon moves per finger move | 1.2 | `CrowdGame.dragGain` |

The twin cannon comes from the **Crate 20** in round 2 (`Crate.upgradeCannon`).

### Gates, crates and obstacles, per round

Positions are in metres from the round's start: x is across the bridge (left is minus), z is along it.

| Round | Piece | Value | Position (x, z) | Width |
|---|---|---|---|---|
| 1 | Swing bar | 1.2 s closed / 1.4 s open | 0, 5.4 | 4.3 long |
| 1 | Gate | x2 | 2.17, 6 | 3.6 |
| 1 | Gate | x5 | 2, 12.05 | 2.5 |
| 1 | Crate | 999 | -2.2, 16.7 | 4 |
| 1 | Tower | 500 HP | 2.2, 21 | |
| 2 | Crate (gives the twin cannon) | 20 | 0, 4.4 | 3.6 |
| 2 | Gates | x3 / x2 | -2.17 / 2.17, 6.9 | 3.6 |
| 2 | PUSH block | 50 | -2.17, 8.9 | 3.6 |
| 2 | Skull gate (slides 0.75) | kills | 2.17, 10.4 | 1.7 |
| 2 | BONUS gate | x5 | -2, 13.4 | 2.5 |
| 2 | Tower | 600 HP | 1.9, 17.4 | |
| 3 | Swing bars | 2 | -4.15 / 4.15, 3.4 | 3.7 long |
| 3 | Gates | x2 / x5 | -2.6 / 2.6, 6 | 2.6 |
| 3 | Skull gate (slides 1.5) | kills | 0, 7.6 | 1.6 |
| 3 | PUSH block / crate | 80 / 40 | -2.6 / 2.6, 9.4-9.8 | 2.6 |
| 3 | BONUS gate | x5 | 0, 12.6 | 2.6 |
| 3 | Gate | x3 | 2.9, 13.6 | 2.5 |
| 3 | Giant boss | 1000 HP | 0, 19.5 | |

A gate's `multiplier` is how many units come out per unit in (0 = skull gate). `labelOverride`
changes its text (for example BONUS). `moveRange` makes it slide.

### End card, text and sound

| Setting | Value | Where |
|---|---|---|
| End card line on the first tap (redirection 0) | "TAKE DOWN EVERY TOWER! / PLAY THE FULL GAME" | `CrowdGame.startTagline` |
| When the CTA comes on the roll to round 2 (redirection 1) | 0.35 of the way | `CrowdGame.round1CtaAt` |
| A tap anywhere on the end card opens the store | on | `Hud.tapAnywhereInstalls` |
| End card line on the boss round | "BEAT THE GIANT BOSS! / PLAY THE FULL GAME" | `CrowdGame.bossTagline` |
| End card line after round 1 (redirection 1) | "NEXT TOWER IS WAITING! / PLAY THE FULL GAME" | `CrowdGame.storeTagline` |
| End card line after long play | "YOU'RE ON A ROLL! / KEEP GOING IN THE FULL GAME" | `CrowdGame.longPlayTagline` |
| Fail popup line (a lost round, redirections 1 to 3) | "SO CLOSE! / PLAY THE FULL GAME" | `CrowdGame.failTagline` |
| A lost round ends the ad with the fail popup (off: roll on / retry) | on | `CrowdGame.endAdOnLoss` |
| Hint banner / on the boss round | "Hold to Shoot" / "Tap to Fight!" | `CrowdGame.playHint`, `storeHint` |
| Round names | ROUND 1, ROUND 2, BOSS ROUND | `Level.title` |
| Silent until the first tap (ad networks require it) | on | `Fx.waitForFirstTap` |
| Master volume | 0.8 | `Fx.volume` |
| Slow motion when a tower falls | 0.55 s at 0.3 speed | `CrowdGame.slowMoTime`, `slowMoSpeed` |

### Camera

The camera copies the reference video's framing (`CrowdGame.referenceFraming`): tilt 41 degrees,
field of view 57, 13.8 m high, 7.7 m behind the cannon. On screens narrower than 0.527 (width /
height) it widens so the bridge still fills the width; on tablets and landscape it shows more
sea at the sides.

<!-- Everything below this line is written by Crowd Cannon > Write Parameters README. Edit above it. -->

## Full reference (values the scene uses)

Every setting of the game's own scripts, read from `Assets/CrowdCannon/Scenes/CrowdCannon.unity`. Select the object named in
the heading in the Hierarchy, and the setting is in its Inspector under the same name. Object references
(models, materials, sounds, other objects) are left out. Settings marked **Luna** can also be changed per
creative in Luna Playground without a new build.

### CrowdGame (on `Crowd Game`)

Runs the ad: rounds, camera, store redirection, end card, difficulty for the whole game.

| Group | Setting | Value | What it does |
|---|---|---|---|
| Track (world units) | Track Half Width `trackHalfWidth` | 4 | Half the bridge's walkable width. Units are kept inside it. |
| Track (world units) | Track Start Z `trackStartZ` | -2 | Where the track starts (the cannon's end), along the bridge. |
| Track (world units) | Track End Z `trackEndZ` | 26 | Where the track ends (the tower's end), along the bridge. Set by the active round. |
| Track (world units) | Breach Distance `breachDistance` | 0.8 | An enemy that gets this close to the cannon (in Z) has reached your base. |
| Track (world units) | Breaches To Lose `breachesToLose` | 6 | Enemies that may reach your base before the level is lost. |
| Controls | Drag Gain `dragGain` | 1.2 | 1 = the cannon moves exactly as far as the finger does at the cannon's depth. |
| Gates | Gates Multiply Enemies `gatesMultiplyEnemies` | on | Enemies running down through a gate are copied too (skull gates let them by). |
| Gates | Gates Multiply Champions `gatesMultiplyChampions` | on | A Champion running through a gate is copied too (as many as the Champion pool holds). |
| Camera | Camera Pitch `cameraPitch` | 41 | Camera tilt in degrees (90 = straight down). |
| Camera | Camera Fov `cameraFov` | 57 | Camera field of view in degrees. Bigger shows more of the bridge. |
| Camera | Reference Framing `referenceFraming` | on | When ticked, the camera sits a fixed height and distance behind the cannon (the reference video's framing), widening the view on narrow screens so the bridge still fills the width. Off: fit the whole stage on screen. |
| Camera | Camera Height `cameraHeight` | 13.8 | Camera height above the bridge. |
| Camera | Camera Back `cameraBack` | 7.7 | How far behind the cannon (along the bridge) the camera sits. |
| Camera | Reference Aspect `referenceAspect` | 0.527 | Screen width / height the framing was matched at. Narrower screens get a wider view. |
| Camera | Bottom Margin `bottomMargin` | 0.17 | Free screen space (fraction of height) below the cannon, for the hint. |
| Camera | Top Margin `topMargin` | 0.06 | Free screen space (fraction of height) above the tower. |
| Camera | Side Margin `sideMargin` | 0.03 | Free screen space (fraction of width) at each side of the bridge. |
| Camera | View Ahead `viewAhead` | 0 | Extra track (metres past the end of this stage) kept in view, so the next stage shows ahead. |
| Stages | Stage Transitions `stageTransitions` | on | After a tower falls, roll on along the bridge to the next stage (instead of a result panel). |
| Stages | Stage Distance `stageDistance` | 30 | Distance between stages along the bridge. Each stage's root sits this far past the last. |
| Stages | Transition Time `transitionTime` | 1.5 | Seconds the roll along the bridge to the next round takes. |
| Playable ad | Playable Mode `playableMode` | on | Show the end card with the Install button after the last level (instead of Play Again). |
| Playable ad | Store On Touch At Stage `storeOnTouchAtStage` | 2 | Redirection 2: arriving on this stage (0 = first) opens the store and shows the end card; the stage is shown but not played. -1: off, every stage is played. |
| Playable ad | Plate Max Viewport Y `plateMaxViewportY` | 0.9 | The tower's HP plate never goes higher than this on screen (0 bottom, 1 top). |
| Store redirection (one Luna Playground creative per option) | Store Redirect `storeRedirect` | 2 | **Luna:** "Store redirection: 0 first tap, 1 end of round 1, 2 entering round 3, 3 after long play". When the store opens (the CTA): 0 first tap, 1 end of round 1, 2 entering round 3 (the base flow), 3 after 40 s. Set per creative in Luna Playground, so one build covers all four. |
| Store redirection (one Luna Playground creative per option) | Long Play Seconds `longPlaySeconds` | 40 | **Luna:** "Long play: seconds before the CTA". Redirection 3: seconds after the playable starts (session time, any round) when the store opens and the end card shows. |
| Store redirection (one Luna Playground creative per option) | Round 1 Cta At `round1CtaAt` | 0.35 | Redirection 1: how far through the roll from round 1 to round 2 (0 start, 1 end) the store opens and the end card shows. |
| Store redirection (one Luna Playground creative per option) | Ios Store Url `iosStoreUrl` | "https://apps.apple.com/pk/app/mob-control/id1562817072" | **Luna:** "App Store link (iOS)". Where INSTALL / DOWNLOAD / a tap on the end card sends iPhone and iPad players. |
| Store redirection (one Luna Playground creative per option) | Android Store Url `androidStoreUrl` | "https://play.google.com/store/apps/details?id=com.vincentb.MobControl" | **Luna:** "Google Play link (Android)". Where INSTALL / DOWNLOAD / a tap on the end card sends Android players. |
| Store redirection (one Luna Playground creative per option) | Long Play Tagline `longPlayTagline` | "YOU'RE ON A ROLL! / KEEP GOING IN THE FULL GAME" | End-card line when the session timer (redirection 3) stops play. |
| Store redirection (one Luna Playground creative per option) | Boss Tagline `bossTagline` | "BEAT THE GIANT BOSS! / PLAY THE FULL GAME" | End-card line when the store opens on a boss stage. |
| Store redirection (one Luna Playground creative per option) | Store Tagline `storeTagline` | "NEXT TOWER IS WAITING! / PLAY THE FULL GAME" | End-card line when the store opens on any other stage. |
| Store redirection (one Luna Playground creative per option) | Fail Tagline `failTagline` | "SO CLOSE! / PLAY THE FULL GAME" | End-card line when a round is lost in the ad (any redirection). |
| Store redirection (one Luna Playground creative per option) | End Ad On Loss `endAdOnLoss` | on | A lost round stops play and shows the end card with DOWNLOAD; the store opens on the player's tap. Off: losses roll on (1, 2) or retry (3). |
| Store redirection (one Luna Playground creative per option) | Start Tagline `startTagline` | "TAKE DOWN EVERY TOWER! / PLAY THE FULL GAME" | End-card line when the first tap opens the store (redirection 0). |
| Store redirection (one Luna Playground creative per option) | Play Hint `playHint` | "Hold to Shoot" | Hint banner on a played stage. |
| Store redirection (one Luna Playground creative per option) | Store Hint `storeHint` | "Tap to Fight!" | Hint banner on the stage where a touch opens the store. |
| Feel | Slow Mo Time `slowMoTime` | 0.55 | Slow motion when a tower falls: seconds and speed. |
| Feel | Slow Mo Speed `slowMoSpeed` | 0.3 | Game speed during that slow motion (1 = normal). |
| Feel | Transition Fov Kick `transitionFovKick` | 7 | Field of view added at the middle of the roll to the next stage (speed feel). |
| Flow | Result Panel Delay `resultPanelDelay` | 1.1 | Seconds between the tower falling (or the breach) and the result panel. |

### Cannon (on `Cannon`)

The player's cannon: aim, fire rate, units per shot, Champion charge, upgrade.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Rail Half Width `railHalfWidth` | 3.3 | How far the cannon can slide either side of the track's centre. |
|  | Fire Rate `fireRate` | 8 | Units fired per second while holding. |
|  | Muzzle Speed `muzzleSpeed` | 10 | Speed units leave the barrel at; they settle to the crowd's run speed. |
|  | Spread `spread` | 0.25 | Sideways scatter of each shot, in world units per second. |
|  | Follow Sharpness `followSharpness` | 30 | How quickly the cannon catches up with the finger. |
| Champion charge | Shots To Charge `shotsToCharge` | 24 | Shots that fill the meter. Releasing with a full meter fires a Champion. 0 turns it off. |
| Champion charge | Meter Color `meterColor` | #FFCC26FF | Champion meter colour while it fills. |
| Champion charge | Meter Full Color `meterFullColor` | #FF9E14FF | Champion meter colour when it is full (release to launch). |
| Upgrades (the item on the "10" crate) | Tier Units Per Shot `tierUnitsPerShot` | [1, 2] | Units fired side by side per shot, per tier. |
| Upgrades (the item on the "10" crate) | Tier Fire Rate `tierFireRate` | [4.5, 4] | Shots per second, per tier. |
| Upgrades (the item on the "10" crate) | Twin Gap `twinGap` | 0.36 | Sideways gap between the units of one shot (twin barrels). |
| Upgrades (the item on the "10" crate) | Smoke Color `smokeColor` | #FFFFFFCC | Colour of the little smoke puff at the muzzle. |

### Boss (on `Round 3/Giant Boss`)

The giant boss in round 3.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Idle Fps `idleFps` | 10 | Speed of the boss's idle animation (frames per second). |
|  | Roar Fps `roarFps` | 16 | Speed of the boss's roar animation (frames per second). |
| Intro | Leap Height `leapHeight` | 5 | How high the boss jumps when it arrives. |
| Intro | Leap Time `leapTime` | 0.6 | Seconds the boss's arrival jump takes. |
| Intro | Roar Delay `roarDelay` | 0.3 | Seconds between landing and the roar. |
| Intro | Roar Time `roarTime` | 1.1 | Seconds the roar lasts (screen shake and BOSS FIGHT banner). |

### Fx (on `Fx`)

Effects and sounds: volumes, puffs, sparks, confetti, screen shake.

| Group | Setting | Value | What it does |
|---|---|---|---|
| Particles (set up by the scene builder) | Confetti Colors `confettiColors` | [#FFD926FF, #40D9FFFF, #FF598CFF, #66FF73FF, #BF73FFFF, #FFFFFFFF] | Colours confetti pieces are picked from. |
| Particles (set up by the scene builder) | Particle Budget `particleBudget` | 90 | Most particles started per frame across all bursts. |
| Shockwave rings | Ring Pool `ringPool` | 8 | Shockwave rings that can show at once. |
| Sounds | Volume `volume` | 0.8 | Master volume of all sounds (0 to 1). |
| Sounds | Muted `muted` | off | Turn every sound off. |
| Sounds | Voices `voices` | 12 | Sounds that can play at once. More = fuller, but heavier on low-end phones. |
| Sounds | Wait For First Tap `waitForFirstTap` | on | Stay silent until the player's first touch, as ad networks require. |

### Hud (on `HUD`)

On-screen text, hint, end card and buttons.

| Group | Setting | Value | What it does |
|---|---|---|---|
| Hint | Finger Travel `fingerTravel` | 230 | How far the tutorial hand slides left and right (screen units). |
| Base | Base Pip Color `basePipColor` | #FF5959FF | Colour of a base life (the red pips at the top right). |
| Base | Base Pip Lost Color `basePipLostColor` | #4C4C59CC | Colour of a lost base life. |
| End card (playable ad) | Tap Anywhere Installs `tapAnywhereInstalls` | on | A tap anywhere on the end card opens the store. Off: only the INSTALL button does. |
| Brand (after the first touch) | Brand Size `brandSize` | 0.76 | Size of the logo and DOWNLOAD button at the top left. |
| Popups and result panel | Win Button Color `winButtonColor` | #47CC5CFF | Result panel button colour after a win. |
| Popups and result panel | Lose Button Color `loseButtonColor` | #FF8C26FF | Result panel button colour after a loss. |
| Popups and result panel | Win Title Color `winTitleColor` | #FFD933FF | Result panel title colour after a win. |
| Popups and result panel | Lose Title Color `loseTitleColor` | #FF7366FF | Result panel title colour after a loss. |

### Crowd (2 in the scene)

A pool of running units (one for the player, one for the enemies): speed, size, clashes.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Team `team` | *differs, see below* | Player (blue, runs up the bridge) or Enemy (red, runs down). |
|  | Max Units `maxUnits` | *differs, see below* | Most units alive at once. Gates stop copying units at this limit. |
|  | Prewarm `prewarm` | *differs, see below* | Units created up front, so the first shots don't stall. |
| Movement | Radius `radius` | 0.32 | Size of one unit for collisions. Smaller packs the crowd tighter. |
| Movement | Speed `speed` | *differs, see below* | Running speed in world units per second. |
| Movement | Acceleration `acceleration` | 6 | How quickly units turn and settle to run speed (per second). |
| Movement | Separation `separation` | 0.7 | How strongly overlapping units push apart, 0 to 1. |
| Movement | Solver Iterations `solverIterations` | 2 | Crowd push-apart passes per frame. More is smoother but costs CPU. |
| Combat | Damage Per Unit `damagePerUnit` | *differs, see below* | Damage one unit does to the tower (or the cannon's base) when it reaches it. |
| Gate copies | Clone Spread `cloneSpread` | *differs, see below* | Sideways gap between a unit and its copies. |
| Look | Bob Height `bobHeight` | 0.08 | How high units bounce while running. |
| Look | Bob Speed `bobSpeed` | *differs, see below* | Steps per second times 2 pi / 2: also drives the run cycle. |
| Look | Lean `lean` | *differs, see below* | How far units lean forward while running (degrees). |
| Look | Death Time `deathTime` | 0.16 | Seconds a unit takes to pop and vanish. |
| Look | Pop Time `popTime` | 0.28 | Seconds a new unit takes to pop up to full size (with a small overshoot). |
| Look | Fx Color `fxColor` | *differs, see below* | Colour of the puff when a unit is knocked out. |

Per object:

| Round | Object | Team | Max Units | Prewarm | Speed | Damage Per Unit | Clone Spread | Bob Speed | Lean | Fx Color |
|---|---|---|---|---|---|---|---|---|---|---|
| - | `Enemy Crowd` | Enemy | 160 | 50 | 3.8 | 10 | 0.4 | 13 | 8 | #FF5959FF |
| - | `Player Crowd` | Player | 500 | 120 | 7 | 1 | 0.55 | 15 | 6 | #4CA6FFFF |

### Champion (12 in the scene)

The big unit launched when the Champion bar is full.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Radius `radius` | 0.8 | Size of the Champion for collisions. |
|  | Speed `speed` | 4.6 | Running speed of the Champion. |
|  | Hit Points `hitPoints` | 30 | Enemies it can knock out before it falls. |
|  | Tower Damage `towerDamage` | 25 | Damage the Champion does to the tower when it reaches it. |
|  | Push Weight `pushWeight` | 15 | How many units it counts as when pushing a barrier. |
|  | Visual Scale `visualScale` | 2.2 | How big the Champion looks compared to a normal unit. |
|  | Acceleration `acceleration` | 4 | How quickly the Champion gets up to speed after launch. |
|  | Crate Hit Interval `crateHitInterval` | 0.04 | Seconds per count the champion takes off a crate it leans on (each costs one hit point). |
| Look (set up by the scene builder) | Bob Speed `bobSpeed` | 9 | Speed of the Champion's running bounce. |
| Look (set up by the scene builder) | Fx Color `fxColor` | #FFD933FF | Colour of the Champion's effects (launch ring, sparks). |

### Level (3 in the scene)

One round. Its pieces are the objects under it.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Title `title` | *differs, see below* | Round name, shown at the top ("LEVEL 1"). |

Per object:

| Round | Object | Title |
|---|---|---|
| Round 1 | `Round 1` | "ROUND 1" |
| Round 2 | `Round 2` | "ROUND 2" |
| Round 3 | `Round 3` | "BOSS ROUND" |

### EnemyTower (3 in the scene)

The enemy tower at the end of a round: HP and how it fires enemies.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Max Hp `maxHp` | *differs, see below* | Tower HP: the number on its plate. Round 1 = 500, round 2 = 600, the boss = 1000. |
|  | Radius `radius` | *differs, see below* | Units closer than this to the tower's centre hit it. |
|  | Reward `reward` | 0 | Coins shown when the tower is destroyed. |
| Enemy fire | Send Enemies `sendEnemies` | on | The tower fires enemy units down the track. |
| Enemy fire | First Shot `firstShot` | *differs, see below* | Seconds after the first touch before it starts firing. |
| Enemy fire | Shots Per Second `shotsPerSecond` | *differs, see below* | Enemies the tower fires per second when the round starts. |
| Enemy fire | Ramp Per Second `rampPerSecond` | *differs, see below* | Fire rate added every second, so the pressure builds. |
| Enemy fire | Max Shots Per Second `maxShotsPerSecond` | *differs, see below* | Most enemies per second the tower ramps up to. |
| Enemy fire | Spread `spread` | *differs, see below* | How wide its shots land across the track. |
| Enemy fire | Launch Height `launchHeight` | *differs, see below* | Height enemy units hop out of the tower from. |
| Enemy squads | Squad Size `squadSize` | *differs, see below* | On top of the steady fire, the tower sends a tight clump of enemies every few seconds. 0 turns squads off. |
| Enemy squads | Squad Growth `squadGrowth` | *differs, see below* | Enemies added to each squad after the last. |
| Enemy squads | Squad First `squadFirst` | *differs, see below* | Seconds after the first touch before the first squad. |
| Enemy squads | Squad Every `squadEvery` | *differs, see below* | Seconds between enemy squads (a tight group down one lane). |
| Enemy squads | Squad Rate `squadRate` | *differs, see below* | Enemies per second while a squad pours out. |

Per object:

| Round | Object | Position (x, z) in its round | Max Hp | Radius | First Shot | Shots Per Second | Ramp Per Second | Max Shots Per Second | Spread | Launch Height | Squad Size | Squad Growth | Squad First | Squad Every | Squad Rate |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Round 1 | `Enemy Tower` | 2.2, 21 | 500 | 1.55 | 1 | 1.6 | 0.08 | 3 | 2.2 | 2.2 | 5 | 2 | 4 | 5 | 10 |
| Round 2 | `Enemy Tower` | 1.9, 17.4 | 600 | 1.55 | 1.2 | 1.2 | 0.05 | 2.4 | 2.6 | 2.2 | 4 | 2 | 5 | 5 | 10 |
| Round 3 | `Giant Boss` | 0, 19.5 | 1000 | 2.1 | 1 | 2 | 0.1 | 4 | 3 | 3.33 | 10 | 3 | 3 | 4.5 | 16 |

### Gate (11 in the scene)

A multiplier gate. Units that pass through are copied.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Multiplier `multiplier` | *differs, see below* | How many units come out per unit that goes in. 0 makes a skull gate that knocks units out. |
|  | Width `width` | *differs, see below* | Width across the track, in world units. |
|  | Depth `depth` | 0.7 | Depth along the track, in world units. |
| Sliding (0 = still) | Move Range `moveRange` | *differs, see below* | How far the gate slides left and right. 0 = it stays still. |
| Sliding (0 = still) | Move Speed `moveSpeed` | *differs, see below* | How fast a sliding gate moves. |
| Visual (set up by the scene builder) | Label Override `labelOverride` | "" | Text shown instead of x<multiplier> (for example BONUS). Empty: x<multiplier>. |
| Visual (set up by the scene builder) | Panel Height `panelHeight` | 0.9 | Height of the gate's glass panel. |
| Visual (set up by the scene builder) | Panel Thickness `panelThickness` | 0.1 | Thickness of the gate's glass panel. |
| Visual (set up by the scene builder) | Post Height `postHeight` | 1.05 | Height of the gate's posts. |

Per object:

| Round | Object | Position (x, z) in its round | Multiplier | Width | Move Range | Move Speed |
|---|---|---|---|---|---|---|
| Round 1 | `Gate x2` | 2.17, 6 | 2 | 3.6 | 0 | 1.4 |
| Round 1 | `Gate x5` | 2, 12.05 | 5 | 2.5 | 0 | 1.4 |
| Round 2 | `Gate Bonus x5` | -2, 13.4 | 5 | 2.5 | 0 | 1.4 |
| Round 2 | `Gate Skull` | 2.17, 10.4 | 0 | 1.7 | 0.75 | 1.7 |
| Round 2 | `Gate x2` | 2.17, 6.9 | 2 | 3.6 | 0 | 1.4 |
| Round 2 | `Gate x3` | -2.17, 6.9 | 3 | 3.6 | 0 | 1.4 |
| Round 3 | `Gate Bonus x5` | 0, 12.6 | 5 | 2.6 | 0 | 1.4 |
| Round 3 | `Gate Skull` | 0, 7.6 | 0 | 1.6 | 1.5 | 1.3 |
| Round 3 | `Gate x2` | -2.6, 6 | 2 | 2.6 | 0 | 1.4 |
| Round 3 | `Gate x3` | 2.9, 13.6 | 3 | 2.5 | 0 | 1.4 |
| Round 3 | `Gate x5` | 2.6, 6 | 5 | 2.6 | 0 | 1.4 |

### Crate (5 in the scene)

A crate that breaks after enough hits and gives a reward (the twin cannon).

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Kind `kind` | *differs, see below* | Break: a crate shot to pieces (gives its reward). Push: a block that soaks up units. |
|  | Count `count` | *differs, see below* | Hits needed. Shown on the block. |
|  | Width `width` | *differs, see below* | Size on the ground, across (X) and along (Z) the track. |
|  | Depth `depth` | *differs, see below* | Size of the crate along the bridge. |
|  | Upgrade Cannon `upgradeCannon` | *differs, see below* | Break: the item on top upgrades the cannon when the block pops. |
| Push | Push Distance `pushDistance` | 1.5 | How far forward the block has moved by the time the count reaches 0. |
| Push | Height `height` | *differs, see below* | Height of the block: it sinks this far into the pit, so its top ends level with the deck. |

Per object:

| Round | Object | Position (x, z) in its round | Kind | Count | Width | Depth | Upgrade Cannon | Height |
|---|---|---|---|---|---|---|---|---|
| Round 1 | `Crate 999` | -2.2, 16.7 | Break | 999 | 4 | 1.3 | off | 1.4 |
| Round 2 | `Crate 20` | 0, 4.4 | Break | 20 | 3.6 | 1.1 | on | 1.5 |
| Round 2 | `Push 50` | -2.17, 8.9 | Push | 50 | 3.6 | 1.15 | off | 1.6 |
| Round 3 | `Crate 40` | 2.6, 9.8 | Break | 40 | 2.6 | 1 | off | 1.35 |
| Round 3 | `Push 80` | -2.6, 9.4 | Push | 80 | 2.6 | 1.1 | off | 1.55 |

### Sweeper (3 in the scene)

A swinging bar that knocks units off the bridge.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Length `length` | *differs, see below* | Length of the swinging bar. |
|  | Thickness `thickness` | 0.64 | Thickness of the swinging bar. |
|  | Closed Angle `closedAngle` | *differs, see below* | Bar angle when it blocks the lane (degrees). |
|  | Open Angle `openAngle` | *differs, see below* | Bar angle when the lane is open (degrees). |
|  | Hold Closed `holdClosed` | *differs, see below* | Seconds the bar stays closed. |
|  | Hold Open `holdOpen` | *differs, see below* | Seconds the bar stays open. |
|  | Swing Time `swingTime` | 0.45 | Seconds one swing takes. |

Per object:

| Round | Object | Position (x, z) in its round | Length | Closed Angle | Open Angle | Hold Closed | Hold Open |
|---|---|---|---|---|---|---|---|
| Round 1 | `Swing Bar` | 0, 5.4 | 4.3 | 180 | 92 | 1.2 | 1.4 |
| Round 3 | `Swing Bar` | -4.15, 3.4 | 3.7 | 0 | 90 | 1.2 | 1.2 |
| Round 3 | `Swing Bar` | 4.15, 3.4 | 3.7 | 180 | 90 | 1.8 | 1.2 |

### Wall (2 in the scene)

A wall units can't pass.

| Group | Setting | Value | What it does |
|---|---|---|---|
|  | Slide Around Ends `slideAroundEnds` | on | Units that hit the end of this wall head-on are nudged sideways so they don't get stuck. |
|  | Slide Bias `slideBias` | 0 | Which way units slide off the wall's ends: 0 = towards the nearer side, -1 = always left, 1 = always right. Use it for walls that touch the track edge. |

Per object:

| Round | Object | Position (x, z) in its round |
|---|---|---|
| Round 1 | `Divider` | 0, 12.6 |
| Round 2 | `Divider` | 0, 9.3 |


## V2 "Canyon Clash" parameters

Set in `Editor/CrowdSceneBuilderV2.cs` (rebuild the V2 scene after changing them).

| Where | Value |
|---|---|
| Enemy crowd speed | 3.8 |
| Brutes (pool) | 6, speed 1.9, breach cost 2 |
| Round 1 tower | HP 700; shots 0.9/s ramping +0.05 to 2.2; squads of 4 from 5.5 s every 5.5 s (+2 each); Brutes from 8 s every 9 s, HP 22 |
| Round 1 layout | walls at x ±1.35; left: x3 then sliding skull gate; middle: x2 then x2; right: crates 10 and 15 guarding x10 MEGA |
| Round 2 tower | HP 800; shots 1.1/s ramping +0.08 to 3.0; squads of 6 every 4.5 s; Brutes from 5 s every 7 s, HP 28 |
| Round 2 layout | sliding x2 / x4 pair, 3 spikes, x3 / skull pair, three crates of 40 |
| Round 3 | Red Warlord fortress, boss HP 1500; store moment only |
| `storeOnTouchAtStage` | 2 |
| `longPlayStopsAtStoreStage` | true |
| Taglines | start "SMASH THROUGH THE CANYON!", store "THE GATE WALL IS NEXT!", boss "BEAT THE RED WARLORD!", long play "YOU'RE UNSTOPPABLE!", fail "SO CLOSE!" |

## V3 "Kraken Island" parameters

Set in `Editor/CrowdSceneBuilderV3.cs` (rebuild the V3 scene after changing them).

| Setting | Value | Where |
|---|---|---|
| Squid HP | 40,000 | `V3BossHp` (`EnemyTower.maxHp`) |
| HP floor: never drops below; reaching it is the CTA | 1,000 | `V3BossMinHp` (`EnemyTower.minHp`) |
| Damage of one blue mob / one Champion | 25 / 625 | `V3DamagePerUnit`, `Champion.towerDamage` |
| First spit after (s) | 1.5 | `EnemyTower.firstShot` |
| Mobs spat per second: start, added per second, max | 1.1, 0.04, 2.8 | `shotsPerSecond`, `rampPerSecond`, `maxShotsPerSecond` |
| Squads: first after, every, size, growth | 4.5 s, 4.8 s, 5, +2 | `squadFirst`, `squadEvery`, `squadSize`, `squadGrowth` |
| Pink mob speed / most at once | 4.2 / 300 | `Crowd.speed`, `Crowd.maxUnits` on Enemy Crowd |
| Mobs that may reach the cannon before the round is lost | 8 | `CrowdGame.breachesToLose` |
| Crate in the right lane (gives the twin cannon) | 100 | `MakeCrate(... "Crate 100" ...)` |
| Gates | x3 and x2 (left lane), x2 (right lane), sliding x2 in front of the squid | `BuildV3Stage1` |
| Camera: height, back, pitch | 18, 10.6, 37 | `game.cameraHeight`, `cameraBack`, `cameraPitch` |
| Rounds | 1 (rounds 2 and 3 removed) | `SetupV3Game` |

Redirections (Luna Playground, `storeRedirect`): 0 first tap · 1 and 2: the squid nearly dead (HP floor) opens the store, a loss shows the fail popup · 3: the store opens at 40 s (`longPlaySeconds`), or earlier at the HP floor.

## V4 "Forest Siege" parameters

Set in `Editor/CrowdSceneBuilderV4.cs` (rebuild the V4 scene after changing them).

| Setting | Round 1 | Round 2 | Round 3 (fortress, store) | Where |
|---|---|---|---|---|
| Tower HP | 5,000 (5.0K) | 2,500 (2.5K) | 12,000 (12.0K) | `V4Tower1Hp`, `V4Tower2Hp`, `V4FortressHp` |
| First shot (s) / per second / ramp / max | 1.5 / 1.6 / 0.08 / 3.2 | 1.2 / 1.2 / 0.06 / 2.8 | 1.5 / 0.9 / 0.04 / 2.3 | `EnemyTower.firstShot`, `shotsPerSecond`, `rampPerSecond`, `maxShotsPerSecond` |
| Squads: first, every, size, growth | 3.5 s, 4.5 s, 6, +2 | 4 s, 4.8 s, 6, +2 | 4 s, 5.5 s, 5, +2 | `squadFirst`, `squadEvery`, `squadSize`, `squadGrowth` |
| Gates | x2 (left), x5 (right), MEGA x6 (right, behind the crate) | x4 (middle), x3 (both sides) | x5 / x3 sliding, x2 sliding | `BuildV4Stage1..3` |
| Enemy tower position | x = -2.4 (left side of the path) | x = -2.4 | x = -2.4 | `V4TowerX` |
| Crates | 50 (gives the twin cannon) | 21 bricks, 15 each | none | `MakeCrate`, `V4BrickHp` |
| Green pipe | mouth x 3.3, z 4.9; 9.6 long; exit at the right edge | | | `MakePipe` |

| Setting | Value | Where |
|---|---|---|
| Damage of one blue mob / one Champion | 10 / 250 | `V4DamagePerUnit`, `Champion.towerDamage` |
| Red mob speed / most at once | 3.8 / 240 | `Crowd.speed`, `Crowd.maxUnits` on Enemy Crowd |
| Most blue mobs at once | 600 | `Crowd.maxUnits` on Player Crowd |
