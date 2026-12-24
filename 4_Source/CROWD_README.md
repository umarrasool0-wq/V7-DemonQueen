# Mob Control playable (Unity + Luna)

**Build steps and every setting with its value: see [PARAMETERS.md](PARAMETERS.md).**

A three-round crowd-cannon playable built from the game's own assets (`Assets/Assets from VOODOO`), on a
wooden plank bridge over the sea in the reference's colours. Rounds 1 and 2 are played. Round 3 brings in a
giant boss, and the first touch there opens the store.

Unity 2022.3.20f1, Built-in render pipeline, Luna 6.1.1 (the Unity Playworks Plugin; Single line used 6.4.0).

## Play it in the Editor

1. Open the project in Unity Hub.
2. Open `Assets/CrowdCannon/Scenes/CrowdCannon.unity` (it is also the only scene in Build Settings).
3. Set the Game view to a portrait size (for example 1080x1920), then press **Play**.
4. Hold the mouse button to fire, and drag left and right to move the cannon.

## Menu: Crowd Cannon

- **Rebuild Scene** remakes the whole scene from code (`Editor/CrowdSceneBuilder*.cs`). It overwrites the
  scene and the generated meshes, materials and prefabs in `Assets/CrowdCannon`, so tune in code, or make
  your Inspector changes after the last rebuild.
- **Run Self-Test** plays the rounds with a simulated finger and checks every mechanic, including a
  sloppier "human" player who must still win rounds 1 and 2, and all four store redirections.
- **Measure Play Mode** plays the game in Play mode by itself and logs frame times ([Probe] lines in the
  Console), with a Profiler breakdown of any frame over 100 ms.

## How it plays

**Round 1** (tower 500)
- "Hold to Shoot" with a hand. Hold to fire a stream of blue mobs and drag to slide the cannon on its rail.
- The first touch brings up the logo and a **DOWNLOAD** button (top left). It opens the store and the game
  keeps going.
- The reference video's layout, positions and sizes. **Right lane:** a lane-wide **x2**, then a narrower
  **x5** further up: one mob becomes 10. **Left lane:** the swing bar, then the **999** crate (a trap that
  eats mobs). Tower on the right.
- No weapon pickup in round 1. The cannon fires 4.5 mobs a second. The tower starts firing after 1 s and
  sends a squad of 5 after 4 s, then a bigger one every 5 s.

**Round 2** (tower 600, a little tricky)
- **First hurdle:** the yellow **20** crate in the middle, with the twin cannon on top. Break it and the
  cannon flies to yours ("DOUBLE SHOT!"): you now fire 2 mobs a shot.
- **Left lane:** x3, then a **PUSH 50** block over a pit, then the gold **BONUS x5** gate.
- **Right lane:** x2, then a red skull gate that slides side to side and knocks out mobs that hit it.
- The tower sits on the right. Its enemies are doubled by the right lane's x2, so it fires a little less
  than round 1's (1.2 a second, rising to 2.4) and sends squads of 4 after 5 s, 2 more each time, every 5 s.
  You have to swing over to meet them.

**Round 3: the giant boss** (power 1000)
- The boss leaps in, lands with a shockwave and roars, and "BOSS FIGHT!" slams onto the screen.
- In front of it: two swing bars, x2 and x5, a sliding skull gate, a **40** crate, a **PUSH 80** block,
  the BONUS x5 and an x3.
- In the ad (store redirection 2, the default), **arriving on round 3 opens the store** and shows the end
  card ("BEAT THE GIANT BOSS!"); the boss lands behind it, and round 3 is not played. With redirection 3 the
  boss is played.

**Throughout**
- The tower or boss fires red enemies and sends squads. A mob and an enemy that meet knock each other out.
  6 enemies reaching the cannon loses (the red pips top right).
- **Gates multiply everyone:** enemies running down through a gate are multiplied too (red sparks), and
  so is the Champion ("x5 CHAMPION!"). Skull gates still only knock out your mobs. Switch either off with
  `gatesMultiplyEnemies` / `gatesMultiplyChampions` on Crowd Game.
- **Champion:** about 24 shots (about 5 s of holding) fill the meter next to the cannon. Then "Release!" shows, and letting go
  fires a giant yellow mob that tramples enemies and hits the tower for 25 (each copy from a gate hits too).
- When a tower falls: slow motion, shockwave rings and confetti, then the crowd poofs away and the bridge
  rolls on to the next round with a whoosh and a camera speed kick.

## Store redirection (the brief's 4 exports)

One build covers all four. **Store redirection** (`storeRedirect` on Crowd Game) is a Luna Playground field
in the "Ad flow" section, so in Playground you make **4 creatives per version**, each with its own value:

| Value | Redirection | What happens |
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

- At every step the logo and **DOWNLOAD** (top left, after the first touch) open the store, and the game
  keeps going.
- **Sound only after the first tap:** the effects stay silent until the player first touches the screen
  (`waitForFirstTap` on Effects). In the ad, the network's mute, pause and resume (sent through Luna) mute
  the sound and pause the game.
- Turn **Playable Mode** off for the normal prototype flow: Next Level, Play Again, Retry.
- Store calls are in `Scripts/StoreLink.cs`: `Luna.Unity.Playable.InstallFullGame(iosLink, androidLink)` and
  `Luna.Unity.LifeCycle.GameEnded()`, sent once. Luna turns them into each network's own call.
- **Store links:** `App Store link (iOS)` and `Google Play link (Android)` on Crowd Game (also Luna Playground
  fields in "Ad flow"). They default to Mob Control's App Store page (id1562817072) and Google Play page
  (com.vincentb.MobControl), and go with every store call.

## Look and feel

- **Bridge:** brown wooden planks with bolts (`Textures/deck_planks.png`), red side rails, wooden posts
  with ring-cut tops and rope. Colours were sampled from the reference video.
- **Surroundings:** blue sea on both sides, sky with clouds, small islands with a lighthouse and rocks.
- **Gates:** blue glass with a cyan rim (`Shaders/Glass.shader`), gold for BONUS, red for skull gates.
  Labels are big white numbers with a dark outline. Gates flash and their label punches when mobs pass.
- **Crates:** yellow with dark navy numbers and a white outline. PUSH blocks are red.
- **Tower:** red keep on stone, battlements and a flag. It flashes white and its HP plate punches on
  every hit.
- **Boss:** the fire-man model (`voodoo_anim/huo`), 7.4 m tall (about 6x a mob), on a red arena ring, with a
  skull HP plate. It's already visible at the far end during round 2.
- **Lighting:** the toon shader is set so a lit surface shows its own colour (no washed-out look).
- **Effects:** muzzle smoke, clash puffs, gate sparks, shockwave rings (crate break, upgrade, boss landing,
  tower fall, Champion hit), "x5!", "UPGRADE!" and "DOUBLE SHOT!" callouts, wall dust, explosion with
  confetti, screen shake.
- **Sounds** (`Audio/`, generated): shoot, gate, pop, clash, tower hit, crate break, wall break and land,
  boom, win, lose, wave, click, upgrade, boss roar, whoosh.
- **Boss roar:** a deep, rounded growl (1.15 s), made by `Tools/make_boss_roar.py`. Change its pitch, growl,
  length or loudness at the top of that script and run `python3 Tools/make_boss_roar.py`.
- **Champion colour:** the cannon turns gold when the Champion is charged. A charge left at the end of a round
  carries into the next round, so the cannon keeps its colour while the bridge rolls on. A retry starts empty.

## Play it in a browser (one HTML file, not the ad)

`Builds/MobControl.html` is the whole game in one file (about 11 MB). Double-click it to play in
Chrome, Safari, Edge or Firefox: no server needed. On a computer it shows a portrait frame; on a phone
it fills the screen. It is **not** the playable ad (too big, no ad-network code); the ad files come from Luna.

To remake it after changing the game (Unity must be closed for the batch build):
1. Build: `Unity -batchmode -buildTarget WebGL -projectPath "<project>" -executeMethod
   CrowdCannon.EditorTools.CrowdTestBuild.BuildWebGL` with `CROWD_TEST_BUILD_DIR=Builds/WebGL` set
   (or run `CrowdTestBuild.BuildWebGL` from the Editor). This writes the plain build to `Builds/WebGL`.
2. Pack: `python3 Tools/make_single_html.py` from the project folder. It writes `Builds/MobControl.html`.

`Builds/WebGL` on its own needs a local web server (browsers block its files from disk), for example
`python3 -m http.server --directory Builds/WebGL`, then open http://localhost:8000.

## Recording the gameplay video (20 to 30 s)

`Editor/CrowdRecorder.cs` plays the game with a scripted player (hold, aim through the gates, launch the
Champion, beat rounds 1 and 2, arrive at the boss) and renders every frame at 1080x1920, 30 fps. It also logs
every sound the game plays. Unity must be closed for the batch run:

1. Record: `Unity -batchmode -buildTarget WebGL -projectPath "<project>" -executeMethod
   CrowdCannon.EditorTools.CrowdRecorder.RunBatch` with `CROWD_REC_DIR=<folder>` and
   `CROWD_REC_FFMPEG=~/Desktop/LUNA/6.1.1/tools/ffmpeg/mac64/ffmpeg`. Optional: `CROWD_REC_SEEDS=7,11,23`
   (one take per seed, to pick the best), `CROWD_REC_REDIRECT` (0 to 3), `CROWD_REC_STILLS=0.6,10.5`
   (lossless PNG stills at those seconds) and `CROWD_REC_NOVIDEO=1` (stills only). A take writes
   `video_only.mp4`, `sounds.tsv` and `marks.tsv` (when each round starts and ends).
2. Mix and cut: `python3 Tools/make_recording.py <folder> out.mp4 --cut 20.4-25.6 --end 34.9 --ffmpeg <ffmpeg>`.
   It mixes the logged sounds into the audio track, removes the `--cut` spans and stops at `--end`.

The deliverable `Deliverables/2_Portal_assets/MobControl_V1_gameplay_30s.mp4` is seed 23 with exactly those
options: a full playthrough is about 33 s, so 5 s of round 2's middle is cut. Each seed always replays the
same game.

## Making the ad (HTML) with Luna

Luna exports from the Editor (its window, or `LunaCLI.Export` below):

1. Open `CrowdCannon.unity`, then open the Luna window from the **Luna** menu and sign in to Luna Playground.
2. Build and upload the creative to Playground.
3. In Playground, check the App Store and Google Play links (they're already in the build), and make 4 creatives with **Store redirection**
   0, 1, 2 and 3 (see above).
4. Download each creative for Unity Ads (the free plan's only network), then run
   `python3 Tools/make_network_exports.py --all Deliverables/3_Exports/V1` to make AppLovin, ironSource,
   Google, Meta, TikTok, Snapchat, Moloco and Mintegral from them (see PARAMETERS.md, "The 9 network files").
5. Check each in the AppLovin playable preview, and check Luna's size report: the brief allows 5 MB, but
   Meta has used a 2 MB cap for playables, so check the Meta export's size.

The Luna plugin is loaded from `~/Desktop/LUNA/6.1.1/scripts` (see `Packages/manifest.json`). If you
move that folder, update the path there. The Luna window is **Tools > Unity Playworks Plugin**.

**Why 6.1.1, not 6.4.0:** Luna 6.4.0's `EditorScripts.dll` uses a Unity 6 type (`PhysicsMaterial`) that
Unity 2022.3 doesn't have. It filled the Console with `TypeLoadException` errors, caused small hitches in
Play mode, and crashed Luna's export. 6.1.1 is built for Unity 2020.3+ and has none of those errors. The
old 6.4.0 `manifest.json`, `packages-lock.json` and `luna.json` are saved in
`SourceFiles_NotInUnity/luna-6.4.0-config-backup/` if you ever need to switch back.
`Editor/LunaEditorGuard.cs` (written for the 6.4.0 errors) is harmless with 6.1.1 and can stay.

**What Luna 6.1.1 doesn't support, and how the game avoids it:**
- `ParticleSystem.EmitParams` (and emitting at a point). The puffs, sparks, dust and confetti are pooled
  sprites that `Fx` moves, fades and turns to the camera itself; their settings are `puffStyle`,
  `sparkStyle`, `dustStyle` and `confettiStyle` on Effects. The scene has no Unity particle systems.
- `AudioListener.pause`. When the ad network pauses or mutes the ad, `StoreLink` sets
  `AudioListener.volume` to 0 (and back) and stops time.
- `Renderer.SetPropertyBlock(null)`. Luna crashes on it, which froze the game when round 2 loaded. The tower
  flash sets a black emission instead of clearing the block. The self-test checks no script passes null.
- Each round has its own white line under the cannon (`rail` on each Level), so it rolls away with that round's
  bridge between rounds.

**Testing the Luna build:** Build Develop serves it at http://localhost:8000. The page only starts when Luna's
preview sends it its start messages, and a background browser tab runs it slowly, so test it in a window
that's in front.

**Rebuild and self-test without clicking:** with Unity open, write `rebuild` and/or `selftest` into
`Temp/crowd_request.txt`. Within a second the Editor does them and writes the result to
`Temp/crowd_result.txt` (`Editor/CrowdAutoTasks.cs`).

**Building:** Luna needs you signed in to Luna Playground in the Account tab, with build rights. If the
build fails with "You do not have a permission to run builds", sign out and back in there.
**Build Develop** (bottom left of the Luna window) makes a local test build. A command-line export also
exists: `Unity -projectPath <project> -executeMethod LunaCLI.Export` (Unity quits when it finishes).

Luna's report shows the file size. AppLovin, Unity and ironSource allow 5 MB. The forest scenery is no
longer used, which removes its textures from the build. The bridge textures are generated and small.

## What's built from your assets

| In the game | From |
|---|---|
| Mobs, enemies and Champion | `voodoo_anim/小兵/小兵_run.fbx`: its run clip baked into 16 meshes, tinted blue, red and yellow |
| Cannon, then twin cannon | `voodoo_anim/炮台/一级炮底座 + 一级炮炮管` and `三级炮底座 + 三级炮炮管` |
| Giant boss | `voodoo_anim/huo/huo/火人_run.fbx` with poses from `火人_idle.fbx` and `火人_攻击.fbx` |
| Hand | the Single line playable's hand |

Generated in `Assets/CrowdCannon`: the bridge, sea, sky and island textures, the glass gates, crates, tower,
swing bars, the logo (text, swap in the image on **HUD > Brand > Logo** and the end card) and the sounds.

## Fixes to the project

- **ToonyColorsPro errors:** the TCP2 package wasn't complete, so its editor scripts and `.tcp2shader`
  files didn't compile. They are moved out of Assets (see below). The materials that used TCP2 shaders
  now use `Playable/Toon Lit` (`CrowdCannon/Shaders`).
- **Pink materials:** materials that used URP shaders, which this Built-in pipeline project doesn't have,
  now use `Playable/Toon Lit` with their textures.
- **Other compile and import errors** came from an Unreal project, half-imported Obi and Dreamteck folders,
  `ClickToMove.cs`, a `firemobs` folder that crashed the importer, two `.unitypackage` files and 3ds Max
  files. All of it is in `SourceFiles_NotInUnity/`, with the same folder paths, so nothing is lost.

## Smoothness

In Editor Play mode (measured with **Measure Play Mode**): median frame 3.8 ms, 99% of frames under 8 ms,
and no frame over 15 ms in round 2. What's left is in the first 2 s after pressing Play: Unity starting
Play mode (about 1.5 s, before the game shows) and Luna's editor errors.

- **Warm-up:** in the Editor, text, sounds, effects and every round are drawn once while Play starts, so
  nothing stalls the first time it appears.
- **Smooth motion:** the run animation has 16 poses, and the cannon follows the finger more tightly.
- **Phones:** the ad runs at 60 fps (phones default to 30).
- **Tips:** set the Game view to a portrait size such as 1080x1920 (not a tablet in the Simulator), and
  turn on VSync in the Game view menu for even frame pacing.

## Screen shapes

The camera matches the reference video's angle (pitch 41, FOV 57, 13.8 m up and 7.7 m behind the
cannon). On taller phones (20:9) it widens so the bridge still fills the width. On 16:9 phones, tablets
and landscape it shows more sea at the sides. The boss's HP plate is kept on screen on every shape
(`plateMaxViewportY`). The UI matches width on tall screens and height on wide ones.

## Where to tune things

Everything is also a field in the Inspector, but **Rebuild Scene** resets it. The round layouts are
`BuildStage1` / `BuildStage2` / `BuildStage3` in `Editor/CrowdSceneBuilder.Stages.cs`. Colours and the
bridge, sea, gates, tower and boss are in `Editor/CrowdSceneBuilder.Look.cs`.

| Object (component) | Fields |
|---|---|
| Cannon (`Cannon`) | `tierFireRate`, `tierUnitsPerShot`, `muzzleSpeed`, `railHalfWidth`, `shotsToCharge` |
| Player Crowd / Enemy Crowd (`Crowd`) | `maxUnits` (500), `speed`, `radius`, `damagePerUnit` |
| Champions (`Champion`) | `hitPoints`, `towerDamage`, `visualScale` |
| Gates (`Gate`) | `multiplier` (0 makes a skull gate), `width`, `labelOverride`, `moveRange`, `moveSpeed` |
| Crates (`Crate`) | `kind` (Break or Push), `count`, `upgradeCannon`, `pushDistance` |
| Swing bar (`Sweeper`) | `holdClosed`, `holdOpen`, `swingTime`, `length`, `closedAngle`, `openAngle` |
| Towers and boss (`EnemyTower`) | `maxHp`, `firstShot`, `shotsPerSecond`, `squadSize`, `squadEvery`, `sendEnemies` |
| Boss (`Boss`) | `leapHeight`, `leapTime`, `roarDelay`, `roarTime`, `idleFps`, `roarFps` |
| Crowd Game (`CrowdGame`) | `storeRedirect` (0 to 3), `longPlaySeconds`, `longPlayHardStop`, `longPlayTagline`, `playableMode`, `storeOnTouchAtStage`, `bossTagline`, `storeTagline`, `storeHint`, `endCardOnLoss`, `breachesToLose`, `gatesMultiplyEnemies`, `gatesMultiplyChampions`, `slowMoTime`, `slowMoSpeed`, `transitionFovKick`, `stageDistance`, `transitionTime` |
| Camera (on Crowd Game) | `referenceFraming`, `cameraPitch`, `cameraFov`, `cameraHeight`, `cameraBack`, `referenceAspect`, `plateMaxViewportY` |
| Effects (`Fx`) | `waitForFirstTap`, `volume`, `muted`, `particleBudget`, `puffStyle`, `sparkStyle`, `dustStyle`, `confettiStyle` (life, speed, size, gravity, spread, spin, max on screen) |

## Notes

- Mobs aren't Animators or physics objects: a light crowd simulation moves up to 500 of them, which keeps
  it fast on phones and works under Luna.
- The pipe from the earlier version is no longer placed in any round (`MakePipe` and `Tunnel` still exist).

## V2 "Canyon Clash" (second deliverable)

V2 uses the same runtime scripts as V1 with a different level, built into its own scene and asset folders so V1 is untouched.

- **Build the scene:** Crowd Cannon > Rebuild V2 Scene (Canyon Clash). Writes `Assets/CrowdCannon/Scenes/CrowdCannonV2.unity` and `Assets/CrowdCannon/V2/` (materials, meshes, prefabs). Code: `Editor/CrowdSceneBuilderV2.cs`.
- **Self-test:** `Editor/CrowdSelfTestV2.cs` (layout, x10 gate, Brutes, difficulty sweep, idle player loses, all 4 redirections, fail popup). Result in `Temp/crowd_selftest_v2.txt`.
- **Brutes:** `Scripts/Brute.cs`. Big enemy with an HP bar; crowd hits lower its HP, a Champion knocks it out, reaching the cannon costs `breachCost` (2) lives. Towers send them via `EnemyTower.bruteFirst / bruteEvery / bruteHp` (`bruteFirst < 0` = none, as in V1).
- **Round 3 never played:** `CrowdGame.longPlayStopsAtStoreStage = true` in V2 makes the 40 s variation also open the store at the fortress.
- **Luna:** Crowd Cannon > Luna: build V2 (or V1) sets Build Settings and `luna.json` scenes. Also pick the scene in the Luna window's Settings > Scenes in Build before Build & Upload. Concept: `MobControl_V2_CanyonClash`.
- **Screenshots / video:** Crowd Cannon > V2 Screenshots (`Temp/V2Shots`); `CrowdRecorder.RecordInEditor("Temp/V2Rec", true, ...)` then `Tools/make_recording.py`.
- **Network files:** `python3 Tools/make_network_exports.py --all <folder>` on the 4 `V2_R*_unityads.html` files.

## V3 "Kraken Island" (third deliverable)

V3 uses the same runtime scripts as V1 and V2: one boss fight on an island path against the giant pink squid
Krill McKraken, laid out after the reference video. Its scene and generated assets are separate, so V1 and V2 are untouched.

- **Build the scene:** Crowd Cannon > Rebuild V3 Scene (Kraken Island). Writes `Assets/CrowdCannon/Scenes/CrowdCannonV3.unity` and `Assets/CrowdCannon/V3/`. Code: `Editor/CrowdSceneBuilderV3.cs` (island, squid, round layout, difficulty, boss bar).
- **One round, unbeatable boss:** the squid's `EnemyTower.minHp` (1,000) stops his HP above 0, so he never dies. `CrowdGame.bossFloorEndsAd` (on in V3) treats reaching that floor as completing the level: the waves stop and the store opens with the end card (`storeTagline`).
- **Top HP bar:** `Scripts/BossBar.cs` draws "Krill McKraken LVL 1", the red bar with a yellow trail and the HP (30000 shows as 30.00K). One blue mob does 25 damage (`Crowd.damagePerUnit`), a Champion 625.
- **Screenshots / test build:** Crowd Cannon > V3 Screenshots (`Temp/V3Shots`, also logs how long a good and an idle player last); Crowd Cannon > V3 WebGL test build (`Builds/WebGL_V3`, then `python3 Tools/make_single_html.py Builds/WebGL_V3 Builds/MobControl_V3_KrakenIsland_test.html`).
- **Luna:** Crowd Cannon > Luna: build V3 sets Build Settings and `luna.json` scenes. Concept: `MobControl_V3_KrakenIsland`.
- **Video:** `CrowdRecorder.RecordV3InEditor("Temp/V3Rec", "7,11,23", "3")`, then `Tools/make_recording.py` (on a Mac; elsewhere use libx264).
- **Network files:** `python3 Tools/make_network_exports.py --all <folder>` on the 4 `V3_R*_unityads.html` files.
- **Editor requests:** `Temp/crowd_request.txt` also takes `v3build`, `v3shots`, `v3webgl`, `v3rec`, `v3luna`.

## V4 "Forest Siege" (fourth deliverable)

V4 uses the same runtime scripts as V1 to V3 on a forest level laid out after the V4 reference video (numbers changed).
Its scene and generated assets are separate (`Scenes/CrowdCannonV4.unity`, `Assets/CrowdCannon/V4/`).

- **Build the scene:** Crowd Cannon > Rebuild V4 Scene (Forest Siege). Code: `Editor/CrowdSceneBuilderV4.cs`.
- **Rounds:** 1 (x2 / x5, 50 crate + MEGA x6, green pipe, tower 5.0K) and 2 (x4 / x3, 15-bricks, tower 2.5K) are played;
  round 3 (the fortress, 12.0K) opens the store, as in V1 and V2 (`storeOnTouchAtStage = 2`, `longPlayStopsAtStoreStage`).
- **HP in thousands:** `EnemyTower.shortHp` shows 5000 as 5.0K. One blue mob does 10 damage (`Crowd.damagePerUnit`), a Champion 250.
- **Screenshots / test build:** Crowd Cannon > V4 Screenshots (`Temp/V4Shots`), Crowd Cannon > V4 WebGL test build (`Builds/WebGL_V4`).
- **Luna:** Crowd Cannon > Luna: build V4. Concept `MobControl_V4_ForestSiege`. If Luna uploads an older level, Luna reused its
  cache: move `LunaTemp/stage1`, `stage2`, `stage3` and `luna-cache.json` out of the way and upload again.
- **Video:** `CrowdRecorder.RecordV4InEditor("Temp/V4Rec", "7,11,23", "2")`, then `Tools/make_recording.py`.
- **Editor requests:** `Temp/crowd_request.txt` also takes `v4build`, `v4shots`, `v4webgl`, `v4rec`, `v4luna`.
