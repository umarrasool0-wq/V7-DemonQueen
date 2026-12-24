# Mob Control "Demon Queen": V7 deliverables

A seventh playable ad for Mob Control, built in Unity with Luna (Unity Playworks) from the game's own assets.
Same controller and mechanics as V1 to V6 (hold to fire a crowd from a cannon, gates multiply it, champions, enemy
towers), in a new night level on a road over a sea of lava, with the game's Demon Queen (魅魔女) as the boss. It is
**built to be lost**: the player gets very close, then the Queen's army wins, so the ad ends on "SO CLOSE! PLAY THE
FULL GAME". This folder holds V7, in the 4 store redirections, for all 9 networks.

## Summary

- **Traps everywhere:** a skull gate sweeping the road, spinning bars, a lava river with one narrow x3 bridge, a
  second skull gate, a third spinning bar with lava at the edges.
- **Power-ups:** an upgrade crate (big cannon) and x2 / x3 gates.
- **Five purple towers** zig-zag up the road, each further away and stronger (2.4K to 4.0K). They send giant
  demons with big HP bars.
- **Boss:** the **Demon Queen** (50K) appears after the last tower. She casts spells and floods the road.
- **Ending:** the player gets her down to about 19%, then gets overrun at about 28 s: "SO CLOSE!".

## What's in this folder

| Folder | Contents |
|---|---|
| `1_Concept/` | `CONCEPT_CARD_V7.png` / `.pdf` (one-page concept card) and `PORTAL_FORM.md` (the text for each field of the portal's concept form). |
| `2_Portal_assets/` | `MobControl_V7_DemonQueen_gameplay.mp4`: 30 s gameplay recording (1080x1920, 30 fps, with sound). `screenshots/`: 7 stills of the flow, ending on the fail popup. |
| `3_Exports/V7/` | The playable files: 4 redirections x 9 networks = 36 files, one folder per network (below). |
| `4_Source/` | The full Unity project, unzipped (V1 to V8 share it). Build steps and every parameter are in `PARAMETERS.md` and `CROWD_README.md` in the project root. |

## Mechanics

| What | How it works |
|---|---|
| Fire | Hold anywhere to fire blue mobs from the cannon. Drag left and right to aim. |
| Skull gates | A red skull gate slides across the road right in front of the cannon; a second one slides behind the lava bridge. Every mob that touches one dies. |
| Spinning bars | Two bars spin side by side near the start, a third spins in the middle before the towers. They knock the crowd aside. |
| Lava | A lava river crosses the road. The only safe way over is a narrow gold **x3** bridge gate; mobs that run into the lava burn. Lava pools also line both edges near the towers. |
| Upgrade crate | Breaking the **40** crate on the left turns the cannon into the big cannon (2 mobs a shot). |
| Gates | x2 and x3 multiply every mob that runs through. |
| Towers | Five purple towers zig-zag up the road, each further away and stronger: 2.4K, 2.4K, 3.0K, 3.2K, 4.0K. They fire red mobs and send giant red demons with big HP bars. |
| Boss | After the last tower, the **Demon Queen** (50K, HP bar at the top) appears with a "BOSS FIGHT!" banner. She idles, casts spells and roars (the game's own model, made lighter for phones). Her waves grow fast and she sends giant demons every few seconds. |
| Ending | She can't be beaten: the player gets her down to her floor (9.5K, about 19%), then her army reaches the cannon at about 28 s. |
| Champion | Firing fills the meter; let go to launch a Champion, who smashes through enemies. |
| Fail | 6 breaches at the cannon lose the level: play stops and "SO CLOSE! PLAY THE FULL GAME" shows with DOWNLOAD. The store opens only on the tap. |

## Exports
One folder per network, each with the same 4 redirections. The network is in every file name.

| Folder | Files | Format | Store call |
|---|---|---|---|
| `UnityAds/` | `V7_R*_unityads.html` | single HTML, MRAID 3.0 (Luna's own export) | `mraid.open()` |
| `AppLovin/` | `V7_R*_applovin.html` | single HTML, MRAID 2.0 | `mraid.open()` |
| `ironSource/` | `V7_R*_ironsource.html` | single HTML, MRAID 2.0 (with the `mraid.js` tag) | `mraid.open()` |
| `Moloco/` | `V7_R*_moloco.html` | single HTML, MRAID 2.0 | `mraid.open()` |
| `Snapchat/` | `V7_R*_snapchat.html` | single HTML, MRAID 2.0 | `mraid.open()` |
| `Meta/` | `V7_R*_meta.html` | single HTML, no MRAID, under 2 MB (1.88 MB) | `FbPlayableAd.onCTAClick()` |
| `Google/` | `V7_R*_google.zip` | zip with `index.html`, `ad.orientation` tag and Google's `exitapi.js` | `ExitApi.exit()` |
| `TikTok/` | `V7_R*_tiktok.zip` | zip with `index.html` + `config.json` (orientation), TikTok Playable SDK | `window.openAppStore()` |
| `Mintegral/` | `V7_R*_mintegral.zip` | zip; zip, folder and HTML share one name | `window.install()`, plus `gameReady()` / `gameEnd()` |

Google, TikTok and Mintegral only accept zip uploads; each zip holds the same single self-contained HTML.
Every file is 1.67 to 1.90 MB (all networks allow 5 MB; Meta's 2 MB cap is met).

### The 4 redirections

The level is built so it can't be cleared: the boss always ends up winning. So redirections 1 to 3 all end on the
fail popup, "SO CLOSE! PLAY THE FULL GAME", and the store opens only when the player taps its DOWNLOAD button.

| File | Redirection | What happens |
|---|---|---|
| `V7_R0_CTA_only_*` | CTA only | The first tap anywhere opens the store and shows the end card. Nothing is played. |
| `V7_R1_end_of_round_1_*` | End of the level | The level is played. It is never won, so it ends on the fail popup; DOWNLOAD opens the store. |
| `V7_R2_win_or_fail_*` | On win or fail | Same: the fail popup when the player is overrun; DOWNLOAD opens the store. |
| `V7_R3_after_40s_*` | Long play, 40 s+ | The store opens at 40 s; in practice the player is overrun first (at about 25 to 30 s) and gets the fail popup. |

A DOWNLOAD button sits top left during play. Store links: App Store `id1562817072`, Google Play `com.vincentb.MobControl`.

## How it was made and checked

- Luna: app **Mob Control**, concept **MobControl_V7_DemonQueen**, 4 creatives `V7_R0_CTA_only` (LPG-NQ53-C75),
  `V7_R1_end_of_round_1` (LPG-NQ54-5C6), `V7_R2_win_or_fail` (LPG-NQ55-4F5), `V7_R3_after_40s` (LPG-NQ56-26F), all in Draft.
  Luna's download held only `V7_R3_after_40s`; R0 to R2 were made from it by changing only the creative ID
  (`window.LUCID`) and the redirection number (`storeRedirect`), which is the only difference between Luna's creatives.
- Luna's free plan exports Unity Ads only. The other 8 networks are made from the Unity Ads files by
  `Tools/make_network_exports.py`: the game is the same, and only the network code at the end of the page is
  swapped for each network's own (table above).
- **Self-test, all 36 files:** each file was opened in a browser with that network's API stubbed. The game starts
  with no errors; in "CTA only" the first tap calls the network's store function; in the other 3, a lost level
  shows the fail popup without opening the store, and DOWNLOAD then calls the network's store function.
  **Result: 36/36 passed.**
- New game code for V7 and V8 (shared scripts, off for V1 to V6): enemy towers that drive toward the cannon (`EnemyTower.advanceSpeed`, `advanceStopZ`), crates that add cannons (`Crate.addCannons`), a boss that casts spells from baked poses (`Boss.castFrames`, `castEvery`), and lava strips (a killing `Gate` dressed as lava). The light Demon Queen is made by `Tools/decimate_queen.py` into `Tools/queen_lod_lite`.
- In the Unity project, **Crowd Cannon > Rebuild V7 Scene (Demon Queen)** builds the level. `CrowdRecorder` (`v7rec` request) plays it with a
  scripted player and records the video.

## Before going live

- **Not yet checked in the networks' own tools.** Recommended: AppLovin playable preview,
  the Google Ads HTML5 Validator, and Mintegral's playable test tool.
- Because the level is never won, R1 and R2 behave the same (fail popup, store on its tap).
- The video and screenshots were recorded with a more detailed copy of the same Demon Queen model; the playable
  files use the lighter one (about 8k vertices, 4 poses) to stay under Meta's 2 MB. The gameplay is identical.

## About this clean copy

- The source zip in `4_Source` holds only what the V7 level uses. Other versions' files and unused original art were removed.
- Open `Assets/CrowdCannon/Scenes/CrowdCannonV7.unity` to play or build.
- The **Crowd Cannon** editor menu (rebuild scene, self-test, recorder) and its original art are not included, so ignore steps in `PARAMETERS.md` and `CROWD_README.md` that use them. They are in the original full source zip.
- **Opens without Luna.** A small stand-in (`Assets/CrowdCannon/Editor/LunaStandIn`) replaces the plugin so the level plays in the Editor. To build the ad, install Luna 6.1.1 and add this line under `dependencies` in `Packages/manifest.json`, with your own path: `"uk.lunalabs.luna": "file:C:/LUNA/6.1.1/scripts",`. The stand-in then switches itself off.
