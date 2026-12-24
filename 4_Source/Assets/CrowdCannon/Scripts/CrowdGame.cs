using UnityEngine;
using UnityEngine.Events;

namespace CrowdCannon
{
    /// <summary>
    /// Runs the game: reads the finger, ticks the cannon, both crowds, champions, gates, barriers and
    /// the enemy tower (which fires enemy units), frames the camera for any screen shape, and handles
    /// winning, losing, the next level and resetting.
    /// Each level is a <see cref="Level"/> root holding its gates, walls, barriers and tower; one is
    /// active at a time. Without levels, the pieces are found in the scene.
    /// </summary>
    public class CrowdGame : MonoBehaviour
    {
        public enum GameState { Ready, Playing, Won, Lost }

        [Header("References")]
        public Camera cam;
        public Cannon cannon;
        [Tooltip("The player's army.")]
        public Crowd crowd;
        [Tooltip("Enemy units fired by the tower. Optional.")]
        public Crowd enemies;
        public Champion[] champions;
        public Hud hud;
        public Fx fx;
        public Level[] levels;

        [Header("Current level (filled in from the active Level)")]
        public EnemyTower tower;
        public Gate[] gates;
        public Wall[] walls;
        public PushBarrier[] barriers;
        public Tunnel[] tunnels;
        public Crate[] crates;
        public Sweeper[] sweepers;

        [Header("Track (world units)")]
        [Tooltip("Half the bridge's walkable width. Units are kept inside it.")]
        public float trackHalfWidth = 4f;
        [Tooltip("Where the track starts (the cannon's end), along the bridge.")]
        public float trackStartZ = -2f;
        [Tooltip("Where the track ends (the tower's end), along the bridge. Set by the active round.")]
        public float trackEndZ = 34f;
        [Tooltip("An enemy that gets this close to the cannon (in Z) has reached your base.")]
        public float breachDistance = 0.8f;
        [Tooltip("Enemies that may reach your base before the level is lost.")]
        public int breachesToLose = 3;

        [Header("Controls")]
        [Tooltip("1 = the cannon moves exactly as far as the finger does at the cannon's depth.")]
        public float dragGain = 1.2f;

        [Header("Gates")]
        [Tooltip("Enemies running down through a gate are copied too (skull gates let them by).")]
        public bool gatesMultiplyEnemies = true;
        [Tooltip("A Champion running through a gate is copied too (as many as the Champion pool holds).")]
        public bool gatesMultiplyChampions = true;

        [Header("Camera")]
        [Tooltip("Camera tilt in degrees (90 = straight down).")]
        public float cameraPitch = 56f;
        [Tooltip("Camera field of view in degrees. Bigger shows more of the bridge.")]
        public float cameraFov = 40f;
        [Tooltip("When ticked, the camera sits a fixed height and distance behind the cannon (the reference video's framing), "
            + "widening the view on narrow screens so the bridge still fills the width. Off: fit the whole stage on screen.")]
        public bool referenceFraming = true;
        [Tooltip("Camera height above the bridge.")]
        public float cameraHeight = 13.8f;
        [Tooltip("How far behind the cannon (along the bridge) the camera sits.")]
        public float cameraBack = 7.7f;
        [Tooltip("Screen width / height the framing was matched at. Narrower screens get a wider view.")]
        public float referenceAspect = 0.527f;
        [Tooltip("Free screen space (fraction of height) below the cannon, for the hint.")]
        public float bottomMargin = 0.12f;
        [Tooltip("Free screen space (fraction of height) above the tower.")]
        public float topMargin = 0.07f;
        [Tooltip("Free screen space (fraction of width) at each side of the bridge.")]
        public float sideMargin = 0.03f;

        [Tooltip("Extra track (metres past the end of this stage) kept in view, so the next stage shows ahead.")]
        public float viewAhead = 8f;

        [Header("Stages")]
        [Tooltip("After a tower falls, roll on along the bridge to the next stage (instead of a result panel).")]
        public bool stageTransitions = true;
        [Tooltip("Distance between stages along the bridge. Each stage's root sits this far past the last.")]
        public float stageDistance = 30f;
        [Tooltip("Seconds the roll along the bridge to the next round takes.")]
        public float transitionTime = 1.5f;
        [Tooltip("Scenery that scrolls back as the game rolls on to the next stage (the bridge and forest).")]
        public Transform scrollRoot;

        [Header("Playable ad")]
        [Tooltip("Show the end card with the Install button after the last level (instead of Play Again).")]
        public bool playableMode = true;
        [Tooltip("Redirection 2: arriving on this stage (0 = first) opens the store and shows the end card; the stage is shown but not played. -1: off, every stage is played.")]
        public int storeOnTouchAtStage = 2;
        [Tooltip("V5: arriving on the store stage does not open the store by itself; the stage waits (not played) and the player's tap opens it.")]
        public bool storeStageWaitsForTap = false;

        /// <summary>When the ad sends the player to the store. One Luna Playground creative per option.</summary>
        public enum StoreRedirect
        {
            /// <summary>The first tap anywhere opens the store and shows the end card.</summary>
            FirstTap = 0,
            /// <summary>Round 1 is won, the bridge rolls on, and on the way to round 2 the store opens with the end card. A loss shows the end card at once.</summary>
            EndOfFirstRound = 1,
            /// <summary>Rounds 1 and 2 are played (a loss shows the end card at once); arriving on round 3 opens the store with the end card, and round 3 is not played.</summary>
            EnterRound3 = 2,
            /// <summary>Every round is played until longPlaySeconds of session time, then the store opens with the end card, in whatever round. A loss before then shows the end card at once.</summary>
            AfterLongPlay = 3,
        }

        [Tooltip("Material that draws the current round's numbers on top of the 3D scene (Playable/UI Overlay).")]
        public Material labelOverlay;
        [Tooltip("The tower's HP plate never goes higher than this on screen (0 bottom, 1 top).")]
        public float plateMaxViewportY = 0.9f;

        [Header("Store redirection (one Luna Playground creative per option)")]
        [Tooltip("When the store opens (the CTA): 0 first tap, 1 end of round 1, 2 entering round 3 (the base flow), 3 after 40 s. Set per creative in Luna Playground, so one build covers all four.")]
        [Range(0, 3)]
        [LunaPlaygroundField("Store redirection: 0 first tap, 1 end of round 1, 2 entering round 3, 3 after long play", 0, "Ad flow")]
        public int storeRedirect = (int)StoreRedirect.EnterRound3;
        [Tooltip("Redirection 3: seconds after the playable starts (session time, any round) when the store opens and the end card shows.")]
        [LunaPlaygroundField("Long play: seconds before the CTA", 1, "Ad flow")]
        public float longPlaySeconds = 40f;
        [Tooltip("Redirection 1: how far through the roll from round 1 to round 2 (0 start, 1 end) the store opens and the end card shows.")]
        [Range(0f, 1f)] public float round1CtaAt = 0.35f;
        [Tooltip("Where INSTALL / DOWNLOAD / a tap on the end card sends iPhone and iPad players.")]
        [LunaPlaygroundField("App Store link (iOS)", 2, "Ad flow")]
        public string iosStoreUrl = StoreLink.DefaultIosUrl;
        [Tooltip("Where INSTALL / DOWNLOAD / a tap on the end card sends Android players.")]
        [LunaPlaygroundField("Google Play link (Android)", 3, "Ad flow")]
        public string androidStoreUrl = StoreLink.DefaultAndroidUrl;
        [Tooltip("End-card line when the session timer (redirection 3) stops play.")]
        public string longPlayTagline = "YOU'RE ON A ROLL!\nKEEP GOING IN THE FULL GAME";

        public StoreRedirect Redirect { get { return (StoreRedirect)Mathf.Clamp(storeRedirect, 0, 3); } }
        /// <summary>Seconds of play over the whole ad (all rounds and retries). Settable for tests.</summary>
        public float TotalPlayTime { get; set; }
        /// <summary>Seconds since the playable started, whatever is happening (pauses from the ad network don't count). Settable for tests.</summary>
        public float SessionTime { get; set; }
        /// <summary>True once the CTA has fired: the end card is up and play has stopped.</summary>
        public bool AdOver { get; private set; }
        [Tooltip("End-card line when the store opens on a boss stage.")]
        public string bossTagline = "BEAT THE GIANT BOSS!\nPLAY THE FULL GAME";
        [Tooltip("End-card line when the store opens on any other stage.")]
        public string storeTagline = "NEXT TOWER IS WAITING!\nPLAY THE FULL GAME";
        [Tooltip("End-card line when a round is lost in the ad (any redirection).")]
        public string failTagline = "SO CLOSE!\nPLAY THE FULL GAME";
        [Tooltip("In the ad, a lost round stops play and shows the end card with DOWNLOAD (the store opens when the player taps it), in every redirection. Off: losses roll on (1, 2) or retry (3) as before.")]
        public bool endAdOnLoss = true;
        [Tooltip("End-card line when the first tap opens the store (redirection 0).")]
        public string startTagline = "TAKE DOWN EVERY TOWER!\nPLAY THE FULL GAME";
        [Tooltip("Hint banner on a played stage.")]
        public string playHint = "Hold to Shoot";
        [Tooltip("Hint banner on the stage where a touch opens the store.")]
        public string storeHint = "Tap to Fight!";

        [Header("Feel")]
        [Tooltip("Slow motion when a tower falls: seconds and speed.")]
        public float slowMoTime = 0.55f;
        [Tooltip("Game speed during that slow motion (1 = normal).")]
        [Range(0.05f, 1f)] public float slowMoSpeed = 0.3f;
        [Tooltip("Field of view added at the middle of the roll to the next stage (speed feel).")]
        public float transitionFovKick = 7f;

        [Header("Flow")]
        [Tooltip("Seconds between the tower falling (or the breach) and the result panel.")]
        public float resultPanelDelay = 1.2f;
        public UnityEvent onLevelComplete;
        public UnityEvent onLevelFailed;

        public GameState State { get; private set; }
        /// <summary>The field of view FitCamera chose for this screen (the transition kick is added to it).</summary>
        public float FittedFov { get; private set; }
        public int LevelIndex { get; private set; }
        public float PlayTime { get; private set; }
        public float WinTime { get; private set; }
        public int Coins { get; private set; }
        public int EnemyShots { get; private set; }
        public int ChampionsLaunched { get; private set; }
        public int Breaches { get; private set; }
        [Header("Brutes (V2)")]
        [Tooltip("Pool of big enemies (Brute). Empty: none.")]
        public Brute[] brutes;
        [Tooltip("Redirection 3 also stops at the store stage (storeOnTouchAtStage): arriving there before longPlaySeconds opens the store. V2 sets it; V1 plays the boss round instead.")]
        public bool longPlayStopsAtStoreStage = false;
        [Tooltip("V3: the boss can't be beaten (EnemyTower.minHp). Knocking him down to that floor completes the round: play stops and the store opens with the end card (storeTagline).")]
        public bool bossFloorEndsAd = false;
        [Tooltip("Seconds between the boss reaching his HP floor and the end card, so the last hits land.")]
        public float bossFloorDelay = 0.6f;
        float floorT;
        /// <summary>Brutes sent this round (for tests).</summary>
        public int BrutesSent { get; private set; }
        float bruteTimer;
        public int SquadsSent { get; private set; }
        public int CratesBroken { get; private set; }
        public bool FirstTouchDone { get; private set; }
        public bool Transitioning { get { return transitionT >= 0f; } }
        public int StoreOpens { get; private set; }
        // ---- Several towers in one round (V5 twin towers, V6 five bases): a chain lead -> partner -> partner...
        const int MaxChain = 16;
        readonly EnemyTower[] otherTowers = new EnemyTower[MaxChain];
        int spawnTurn;

        /// <summary>The first tower of the current round's chain.</summary>
        EnemyTower LeadTower()
        {
            Level lv = levels != null && LevelIndex >= 0 && LevelIndex < levels.Length ? levels[LevelIndex] : null;
            return lv != null && lv.tower != null ? lv.tower : tower;
        }

        static EnemyTower ChainAt(EnemyTower lead, int index)
        {
            EnemyTower t = lead;
            for (int i = 0; i < index && t != null; i++) t = t.partner;
            return t;
        }

        static int ChainLength(EnemyTower lead)
        {
            int n = 0;
            for (EnemyTower t = lead; t != null && n < MaxChain; t = t.partner) n++;
            return n;
        }

        /// <summary>Collects the standing towers of the chain other than the current target. Returns how many.</summary>
        public int RefreshOtherTowers()
        {
            int c = 0;
            EnemyTower lead = LeadTower();
            if (lead == null || lead.partner == null) return 0;
            int n = ChainLength(lead);
            for (int i = 0; i < n; i++)
            {
                EnemyTower t = ChainAt(lead, i);
                if (t != null && t != tower && !t.Destroyed && !t.Hidden) otherTowers[c++] = t;
            }
            return c;
        }

        public EnemyTower OtherTower(int i) { return otherTowers[i]; }

        /// <summary>The tower that fires the next enemy: the standing towers of the chain take turns.</summary>
        EnemyTower SpawnTower()
        {
            EnemyTower lead = LeadTower();
            if (lead == null || lead.partner == null) return tower;
            int n = ChainLength(lead);
            for (int k = 0; k < n; k++)
            {
                EnemyTower c = ChainAt(lead, (spawnTurn + k) % n);
                if (c != null && !c.Destroyed && !c.Hidden) { spawnTurn = (spawnTurn + k + 1) % n; return c; }
            }
            return tower;
        }

        /// <summary>A standing tower of the chain that sends Brutes (V6: the big base). Null if none is left.</summary>
        EnemyTower BruteTower()
        {
            EnemyTower lead = LeadTower();
            if (lead == null || lead.partner == null) return tower != null && tower.sendsBrutes ? tower : null;
            int n = ChainLength(lead);
            for (int k = 0; k < n; k++)
            {
                EnemyTower c = ChainAt(lead, (spawnTurn + k) % n);
                if (c != null && !c.Destroyed && !c.Hidden && c.sendsBrutes) return c;
            }
            return null;
        }

        void ResetChain(EnemyTower lead)
        {
            int n = ChainLength(lead);
            for (int i = 0; i < n; i++) { EnemyTower t = ChainAt(lead, i); if (t != null) t.ResetTower(); }
        }

        [Tooltip("V6: the +1 conveyor (green crates that add cannons once their blocker breaks). Optional.")]
        public PlusConveyor conveyor;
        [Tooltip("V6: a second conveyor (the +99 lane). Optional.")]
        public PlusConveyor conveyor2;

        /// <summary>The current stage's boss (null on tower stages).</summary>
        public Boss CurrentBoss { get { return tower != null ? tower.boss : null; } }

        /// <summary>Past this Z, player units stop running straight and head for the tower.</summary>
        public float TowerApproachZ { get; private set; }
        /// <summary>Enemies at or below this Z have reached the cannon.</summary>
        public float BreachZ { get { return (cannon != null ? cannon.transform.position.z : trackStartZ) + breachDistance; } }

        bool pointerDown;
        float dragStartScreenX;
        float dragStartCannonX;
        float worldPerPixel = 0.01f;
        float resultTimer = -1f;
        float enemyClock;
        float enemyShotBank;
        float squadTimer;
        float squadBank;
        int squadPending;
        float squadX;
        int[] pushBuffer = new int[0];
        bool[] barrierLanded = new bool[0];
        int lastScreenW;
        int lastScreenH;
        float glowTimer;
        float trailTimer;
        Vector3 camHome;
        bool carryCharge;
        float shake;
        bool setUp;
        float transitionT = -1f;
        float scrolled;
        float slowMo;
        bool[] gateCalled = new bool[0];

        void Start()
        {
            Setup();
        }

        public void Setup()
        {
            StoreLink.SetLinks(iosStoreUrl, androidStoreUrl);
            if (cam == null) cam = Camera.main;
            if (cannon == null) cannon = FindObjectOfType<Cannon>();
            if (hud == null) hud = FindObjectOfType<Hud>();
            if (fx == null) fx = FindObjectOfType<Fx>();
            if (crowd == null || enemies == null)
            {
                Crowd[] all = FindObjectsOfType<Crowd>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].team == Crowd.Team.Player && crowd == null) crowd = all[i];
                    if (all[i].team == Crowd.Team.Enemy && enemies == null) enemies = all[i];
                }
            }
            if (champions == null) champions = new Champion[0];

            if (crowd != null) crowd.Init(this);
            if (enemies != null) enemies.Init(this);
            if (fx != null) fx.Init();
            if (hud != null) hud.Init(this);
            setUp = true;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Application.targetFrameRate = 60; // phones default to 30
#endif
#if !UNITY_EDITOR
            StoreLink.HookNetworkEvents();
#endif
            LoadLevel(LevelIndex);
#if UNITY_EDITOR
            if (Application.isPlaying) WarmUp();
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Does every first-time job up front so nothing stalls mid-play in the Editor: builds the font
        /// glyphs the labels use, loads the sounds, and draws every stage, unit and effect once.
        /// </summary>
        void WarmUp()
        {
            const string glyphs = "0123456789xX!+-.,:?%ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ";
            foreach (UnityEngine.UI.Text t in FindObjectsOfType<UnityEngine.UI.Text>(true))
            {
                if (t.font == null || !t.font.dynamic) continue;
                t.font.RequestCharactersInTexture(glyphs, t.fontSize, t.fontStyle);
                if (t.resizeTextForBestFit)
                    for (int s = t.resizeTextMinSize; s <= t.resizeTextMaxSize; s += 8) t.font.RequestCharactersInTexture(glyphs, s, t.fontStyle);
            }
            if (fx != null)
                foreach (AudioClip clip in new[] { fx.shoot, fx.gate, fx.clash, fx.towerHit, fx.wallBreak, fx.wallLand, fx.boom, fx.win, fx.lose, fx.wave, fx.click, fx.upgrade, fx.bossRoar, fx.whoosh, fx.pop, fx.crateBreak })
                    if (clip != null) clip.LoadAudioData();

            // Draw everything once from high above, into a small texture.
            bool[] wasActive = new bool[levels != null ? levels.Length : 0];
            for (int i = 0; i < wasActive.Length; i++) { wasActive[i] = levels[i].gameObject.activeSelf; levels[i].gameObject.SetActive(true); }
            if (crowd != null) crowd.Spawn(new Vector2(0f, 4f), Vector2.zero, 0, 1f);
            if (enemies != null) enemies.Spawn(new Vector2(1f, 6f), Vector2.zero, 0, 1f);
            if (champions.Length > 0) champions[0].Launch(new Vector2(-1f, 5f), 0f);
            if (fx != null)
            {
                Vector3 at = new Vector3(0f, 1f, 6f);
                fx.Puff(at, Color.white, 1); fx.Sparks(at, Color.white, 1); fx.Dust(at, 1); fx.Confetti(at, 1);
                fx.Ring(at, Color.white, 2f);
            }
            Vector3 camPos = cam.transform.position;
            Quaternion camRot = cam.transform.rotation;
            float fov = cam.fieldOfView;
            RenderTexture old = cam.targetTexture;
            RenderTexture rt = RenderTexture.GetTemporary(256, 256, 24);
            cam.targetTexture = rt;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 140f, stageDistance), Quaternion.Euler(90f, 0f, 0f));
            cam.fieldOfView = 100f;
            cam.Render();
            cam.transform.SetPositionAndRotation(camPos, camRot);
            cam.fieldOfView = fov;
            cam.Render();
            cam.targetTexture = old;
            RenderTexture.ReleaseTemporary(rt);
            for (int i = 0; i < wasActive.Length; i++) levels[i].gameObject.SetActive(wasActive[i]);
            if (crowd != null) crowd.Clear();
            if (enemies != null) enemies.Clear();
            for (int c = 0; c < champions.Length; c++) champions[c].Hide();
            if (fx != null) fx.ClearAll();
        }
#endif

        /// <summary>Turns on level <paramref name="index"/> (wrapping round) and resets it.</summary>
        public void LoadLevel(int index)
        {
            if (levels != null && levels.Length > 0)
            {
                LevelIndex = ((index % levels.Length) + levels.Length) % levels.Length;
                for (int i = 0; i < levels.Length; i++)
                {
                    levels[i].gameObject.SetActive(i == LevelIndex);
                    levels[i].SetLabelsOnTop(labelOverlay, i == LevelIndex);
                }
                Level lv = levels[LevelIndex];
                gates = lv.gates ?? new Gate[0];
                walls = lv.walls ?? new Wall[0];
                barriers = lv.barriers ?? new PushBarrier[0];
                tunnels = lv.tunnels ?? new Tunnel[0];
                crates = lv.crates ?? new Crate[0];
                sweepers = lv.sweepers ?? new Sweeper[0];
                tower = lv.tower;
                if (hud != null) hud.SetLevelTitle(lv.title);
                PlaceStages(0f);
                // The next stage is in view ahead: show it in its starting state.
                if (LevelIndex + 1 < levels.Length) PreviewLevel(levels[LevelIndex + 1]);
            }
            else
            {
                LevelIndex = 0;
                if (tower == null) tower = FindObjectOfType<EnemyTower>();
                if (gates == null || gates.Length == 0) gates = FindObjectsOfType<Gate>();
                if (walls == null || walls.Length == 0) walls = FindObjectsOfType<Wall>();
                if (barriers == null || barriers.Length == 0) barriers = FindObjectsOfType<PushBarrier>();
                if (tunnels == null || tunnels.Length == 0) tunnels = FindObjectsOfType<Tunnel>();
                if (crates == null || crates.Length == 0) crates = FindObjectsOfType<Crate>();
                if (sweepers == null || sweepers.Length == 0) sweepers = FindObjectsOfType<Sweeper>();
            }
            if (LevelIndex == 0 && cannon != null) cannon.SetTier(0);
            barrierLanded = new bool[barriers.Length];

            for (int g = 0; g < gates.Length; g++)
            {
                gates[g].index = g % 31;
                gates[g].Setup();
            }
            if (gates.Length > 31) Debug.LogWarning("[CrowdCannon] More than 31 gates in a level: some share a slot.");

            TowerApproachZ = trackStartZ;
            for (int b = 0; b < barriers.Length; b++) TowerApproachZ = Mathf.Max(TowerApproachZ, barriers[b].BackZ);
            // Gates past the tower (seen further up the bridge) don't hold units back.
            for (int g = 0; g < gates.Length; g++)
                if (tower == null || gates[g].Z < tower.transform.position.z) TowerApproachZ = Mathf.Max(TowerApproachZ, gates[g].Z + 1f);
            for (int w = 0; w < walls.Length; w++) TowerApproachZ = Mathf.Max(TowerApproachZ, walls[w].MaxZ + 0.5f);
            for (int t = 0; t < tunnels.Length; t++) TowerApproachZ = Mathf.Max(TowerApproachZ, tunnels[t].ExitZ + 0.5f);
            for (int c = 0; c < crates.Length; c++) TowerApproachZ = Mathf.Max(TowerApproachZ, (crates[c].kind == Crate.Kind.Push ? crates[c].PitMaxZ : crates[c].MaxZ) + 0.5f);

            gateCalled = new bool[gates.Length];
            FitCamera();
            ResetLevel();
            if (CurrentBoss != null && LevelIndex > 0)
            {
                CurrentBoss.PlayIntro();
                if (fx != null) fx.Play(Sound.Whoosh, 0.7f, 0.8f);
            }
        }

        /// <summary>True on the stage where the first touch opens the store (playable ad).</summary>
        public bool IsStoreStage { get { return playableMode && (Redirect == StoreRedirect.EnterRound3 || (longPlayStopsAtStoreStage && Redirect == StoreRedirect.AfterLongPlay)) && storeOnTouchAtStage >= 0 && LevelIndex == storeOnTouchAtStage && LevelIndex > 0; } }

        /// <summary>Puts the current level back to its start: no units, full tower, closed barriers.</summary>
        public void ResetLevel()
        {
            State = GameState.Ready;
            PlayTime = 0f;
            WinTime = 0f;
            floorT = 0f;
            EnemyShots = 0;
            ChampionsLaunched = 0;
            enemyClock = 0f;
            enemyShotBank = 0f;
            squadTimer = 0f;
            bruteTimer = 0f;
            BrutesSent = 0;
            HideBrutes();
            squadBank = 0f;
            squadPending = 0;
            SquadsSent = 0;
            Breaches = 0;
            resultTimer = -1f;
            transitionT = -1f;
            AdOver = false;
            pointerDown = false;
            shake = 0f;
            if (crowd != null) crowd.Clear();
            if (enemies != null) enemies.Clear();
            for (int c = 0; c < champions.Length; c++) champions[c].Hide();
            if (cannon != null) cannon.ResetCannon(carryCharge);
            carryCharge = false;
            if (levels != null && LevelIndex >= 0 && LevelIndex < levels.Length && levels[LevelIndex] != null && levels[LevelIndex].tower != null) tower = levels[LevelIndex].tower;
            if (tower != null) ResetChain(tower);
            spawnTurn = 0;
            if (conveyor != null) conveyor.ResetConveyor();
            if (conveyor2 != null) conveyor2.ResetConveyor();
            for (int g = 0; g < gates.Length; g++) gates[g].ResetGate();
            for (int t = 0; t < tunnels.Length; t++) tunnels[t].ResetTunnel();
            for (int c = 0; c < crates.Length; c++) crates[c].ResetCrate();
            for (int s = 0; s < sweepers.Length; s++) sweepers[s].ResetSweeper();
            CratesBroken = 0;
            transitionT = -1f;
            for (int b = 0; b < barriers.Length; b++)
            {
                barriers[b].ResetBarrier();
                barrierLanded[b] = false;
            }
            for (int g = 0; g < gateCalled.Length; g++) gateCalled[g] = false;
            slowMo = 0f;
            if (hud != null)
            {
                hud.ResetHud();
                hud.SetHintText(IsStoreStage ? storeHint : playHint);
                hud.SetBase(breachesToLose, breachesToLose);
                // The hint is for the very first touch; the logo and Download stay once shown.
                // On the store stage it comes back: that touch is the call to action.
                if (FirstTouchDone) { if (!IsStoreStage) hud.HideHint(); hud.ShowBrand(); }
            }
            if (fx != null) fx.ClearAll();
            if (cam != null) cam.transform.position = camHome;
        }

        /// <summary>The result panel's button: next level after a win, the same level after a loss.</summary>
        public void OnResultButton()
        {
            if (State == GameState.Won) LoadLevel(LevelIndex + 1);
            else
            {
                StoreLink.LevelRetry(LevelIndex + 1);
                ResetLevel();
            }
        }

        public bool HasNextLevel { get { return levels != null && LevelIndex < levels.Length - 1; } }

        void Update()
        {
            if (!setUp) return;
            if (Screen.width != lastScreenW || Screen.height != lastScreenH) FitCamera();
            SessionTime += Time.deltaTime;
            ReadInput();
            // A long frame (tab switch, a hitch while loading) is played as a few short steps, so
            // fast units never skip through walls; anything past 0.1 s is dropped.
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (slowMo > 0f)
            {
                slowMo -= dt;
                float ease = Mathf.Clamp01(slowMo / 0.2f);
                dt *= Mathf.Lerp(1f, slowMoSpeed, ease);
            }
            while (dt > 0.0001f)
            {
                float step = Mathf.Min(dt, 1f / 30f);
                Tick(step);
                dt -= step;
            }
        }

        void ReadInput()
        {
            if (State == GameState.Won || State == GameState.Lost) return;
            if (Input.GetMouseButtonDown(0)) PointerDown(Input.mousePosition);
            else if (pointerDown && Input.GetMouseButton(0)) PointerMove(Input.mousePosition);
            if (pointerDown && Input.GetMouseButtonUp(0)) PointerUp();
        }

        public void PointerDown(Vector2 screen)
        {
            // Ad networks allow sound only after the player's first touch.
            if (fx != null) fx.Unlock();
            if (State == GameState.Won || State == GameState.Lost || cannon == null) return;
            if (Transitioning || (hud != null && hud.EndCardShown)) return;
            if (playableMode && Redirect == StoreRedirect.FirstTap)
            {
                // Redirection 0: the first tap anywhere is the call to action.
                FirstTouchDone = true;
                OpenStoreAndEndCard(true, startTagline);
                return;
            }
            if (State == GameState.Ready && IsStoreStage)
            {
                // As in the reference video: the next stage is shown, and touching it goes to the store.
                OpenStoreAndEndCard(true, CurrentBoss != null ? bossTagline : storeTagline);
                return;
            }
            pointerDown = true;
            dragStartScreenX = screen.x;
            dragStartCannonX = cannon.TargetX;
            cannon.SetHolding(true);
            if (!FirstTouchDone)
            {
                FirstTouchDone = true;
                if (hud != null) hud.ShowBrand();
            }
            if (State == GameState.Ready)
            {
                State = GameState.Playing;
                StoreLink.GameStarted();
                StoreLink.LevelStart(LevelIndex + 1);
                if (hud != null) hud.HideHint();
            }
        }

        public void PointerMove(Vector2 screen)
        {
            if (!pointerDown || cannon == null) return;
            cannon.SetTargetX(dragStartCannonX + (screen.x - dragStartScreenX) * worldPerPixel * dragGain);
        }

        public void PointerUp()
        {
            pointerDown = false;
            if (cannon == null) return;
            cannon.SetHolding(false);
            if (State == GameState.Playing && cannon.Charged) LaunchChampion();
        }

        /// <summary>Fires a Champion from the cannon if one is free. Returns false if none was fired.</summary>
        public bool LaunchChampion()
        {
            if (cannon == null) return false;
            for (int c = 0; c < champions.Length; c++)
            {
                if (champions[c].Active) continue;
                if (!cannon.ConsumeCharge()) return false;
                champions[c].Launch(new Vector2(cannon.X, cannon.MuzzleZ + 0.4f), 9f);
                ChampionsLaunched++;
                shake = Mathf.Max(shake, 0.4f);
                if (fx != null)
                {
                    fx.Play(Sound.ChampionLaunch, 1.3f);
                    fx.Sparks(new Vector3(cannon.X, 1.2f, cannon.MuzzleZ), new Color(1f, 0.85f, 0.2f), 20);
                    fx.Dust(new Vector3(cannon.X, 0.3f, cannon.MuzzleZ), 6);
                }
                return true;
            }
            return false;
        }

        /// <summary>One simulation step. Update calls it; tests call it directly.</summary>
        public void Tick(float dt)
        {
            bool over = State == GameState.Won || State == GameState.Lost;
            if (State == GameState.Playing)
            {
                PlayTime += dt;
                TotalPlayTime += dt;
            }
            // Redirection 3: at longPlaySeconds of session time the CTA fires, in whatever round.
            if (playableMode && Redirect == StoreRedirect.AfterLongPlay && !AdOver && SessionTime >= longPlaySeconds)
                OpenStoreAndEndCard(true, longPlayTagline);
            if (fx != null) fx.Tick(dt);
            if (transitionT >= 0f)
            {
                TickTransition(dt);
                if (hud != null) hud.Tick(dt);
                return;
            }
            if (AdOver)
            {
                TickAdOver(dt);
                return;
            }
            EnemyTower.AdvanceEnabled = State == GameState.Playing;
            for (int s = 0; s < sweepers.Length; s++) sweepers[s].Tick(dt);
            if (cannon != null) cannon.Tick(dt, over ? null : crowd, fx);
            if (hud != null) hud.SetChampionHint(!over && pointerDown && cannon != null && cannon.Charged);
            // Charged: gold rings keep pulsing out under the cannon until it's released.
            glowTimer -= dt;
            if (!over && cannon != null && cannon.Charged && fx != null && glowTimer <= 0f)
            {
                glowTimer = 0.32f;
                Vector3 c = cannon.transform.position;
                fx.Ring(new Vector3(c.x, 0.06f, c.z), new Color(1f, 0.72f, 0.2f, 0.85f), 3.4f, 0.45f);
            }
            for (int g = 0; g < gates.Length; g++) gates[g].Tick(dt);
            FireEnemies(dt);
            if (crowd != null) crowd.Tick(dt);
            for (int t = 0; t < tunnels.Length; t++) tunnels[t].Tick(dt, crowd);
            if (enemies != null) enemies.Tick(dt);
            for (int c = 0; c < crates.Length; c++)
            {
                crates[c].Tick(dt);
                if (crates[c].TakeItem()) OnUpgradeArrived(crates[c]);
            }
            if (crowd != null && enemies != null) crowd.Clash(enemies);
            for (int b = 0; brutes != null && b < brutes.Length; b++) if (brutes[b] != null) brutes[b].Tick(dt, this);

            int[] pushing = PushCountsBuffer(barriers.Length);
            if (crowd == null) for (int b = 0; b < barriers.Length; b++) pushing[b] = 0;
            for (int c = 0; c < champions.Length; c++) champions[c].Tick(dt, this, pushing);
            for (int b = 0; b < barriers.Length; b++)
            {
                if (barriers[b].ReportPushing(pushing[b])) OnBarrierOpened(barriers[b]);
                barriers[b].Tick(dt);
                if (barriers[b].Landed && !barrierLanded[b])
                {
                    barrierLanded[b] = true;
                    OnBarrierLanded(barriers[b]);
                }
            }
            if (tower != null) tower.Tick(dt);
            {
                EnemyTower lead = LeadTower();
                int chain = lead != null && lead.partner != null ? ChainLength(lead) : 0;
                for (int i = 0; i < chain; i++) { EnemyTower t = ChainAt(lead, i); if (t != null && t != tower) t.Tick(dt); }
            }
            if (conveyor != null && State == GameState.Playing) conveyor.Tick(dt, this);
            if (conveyor2 != null && State == GameState.Playing) conveyor2.Tick(dt, this);
            Boss boss = CurrentBoss;
            if (boss != null && !(tower != null && tower.Destroyed))
            {
                boss.Tick(dt);
                if (boss.TakeLanded()) OnBossLanded(boss);
                if (boss.TakeRoar()) OnBossRoar(boss);
            }

            // Twin towers: the first one down hands the round over to the other.
            if (!over && tower != null && tower.Destroyed)
            {
                if (RefreshOtherTowers() > 0) tower = otherTowers[0];
                else
                {
                    // V6: every base is down; a dormant tower of the chain (the giant boss) appears.
                    EnemyTower lead = LeadTower();
                    int chain = ChainLength(lead);
                    for (int i = 0; i < chain; i++)
                    {
                        EnemyTower d = ChainAt(lead, i);
                        if (d == null || !d.Hidden) continue;
                        d.Wake();
                        tower = d;
                        enemyClock = 0f;
                        if (fx != null) { fx.Play(Sound.Wave, 0.7f, 0.9f); fx.Ring(d.transform.position + Vector3.up * 0.1f, new Color(1f, 0.8f, 0.2f, 0.9f), 9f, 0.6f); }
                        if (hud != null) hud.Pop(d.transform.position + Vector3.up * 6f, "BOSS!", new Color(1f, 0.35f, 0.3f), 1.6f);
                        break;
                    }
                }
            }
            if (!over && tower != null && tower.Destroyed) Win();
            // V3: the boss knocked down to his HP floor completes the round (he stays alive): the CTA.
            if (bossFloorEndsAd && !over && !AdOver && State == GameState.Playing && tower != null && tower.minHp > 0 && tower.Hp <= tower.minHp)
            {
                floorT += dt;
                if (floorT >= bossFloorDelay)
                {
                    if (enemies != null) enemies.KillAll();
                    if (fx != null) fx.Play(Sound.Win);
                    OpenStoreAndEndCard(true, storeTagline);
                }
            }

            if (resultTimer >= 0f)
            {
                resultTimer += dt;
                if (resultTimer >= resultPanelDelay)
                {
                    resultTimer = -1f;
                    bool won = State == GameState.Won;
                    if (!won && EndsOnLoss)
                    {
                        // A lost round ends the ad: the same DOWNLOAD end card as a won one, with the loss line.
                        // The store opens only when the player taps DOWNLOAD (networks block redirects without a tap).
                        ShowFailEndCard();
                    }
                    else if (ShouldShowEndCard(won))
                    {
                        if (hud != null) hud.ShowEndCard(won, null);
                        StoreLink.GameEnded();
                    }
                    else if ((won || LostRoundRollsOn) && stageTransitions && HasNextLevel)
                    {
                        StartTransition();
                    }
                    else if (hud != null)
                    {
                        hud.ShowResult(won, won && tower != null ? tower.reward : 0, won ? (HasNextLevel ? "NEXT LEVEL" : "PLAY AGAIN") : "RETRY");
                    }
                    if (fx != null) fx.Play(won ? Sound.Win : Sound.Lose);
                }
            }
            if (hud != null) hud.Tick(dt);
            TickCamera(dt);
        }

        /// <summary>The ad is over: play stops where it is. The boss still lands behind the end card, without the roar or the BOSS FIGHT banner.</summary>
        void TickAdOver(float dt)
        {
            Boss boss = CurrentBoss;
            if (boss != null && !(tower != null && tower.Destroyed))
            {
                boss.Tick(dt);
                if (boss.TakeLanded()) OnBossLanded(boss);
                boss.TakeRoar();
            }
            if (hud != null) hud.Tick(dt);
            TickCamera(dt);
        }

        void TickCamera(float dt)
        {
            if (cam != null)
            {
                shake = Mathf.Max(0f, shake - dt * 2.5f);
                float s = shake * shake * 0.35f;
                cam.transform.position = camHome + (s > 0f ? new Vector3(Random.Range(-s, s), Random.Range(-s, s), 0f) : Vector3.zero);
                if (tower != null && !Transitioning) tower.KeepPlateOnScreen(cam, plateMaxViewportY);
            }
        }

        /// <summary>Whether a round that just ended (won or lost) shows the end card: the last round, except in redirection 3, where the session timer ends the ad.</summary>
        public bool ShouldShowEndCard(bool won)
        {
            if (!playableMode) return false;
            if (Redirect == StoreRedirect.AfterLongPlay) return false;
            return !HasNextLevel;
        }

        /// <summary>In the ad, a lost round shows the end card (DOWNLOAD) and play stops, in every redirection.</summary>
        public bool EndsOnLoss { get { return playableMode && endAdOnLoss; } }

        /// <summary>Only with endAdOnLoss off: redirections 1 and 2 roll a lost round on to the next one like a won one.</summary>
        public bool LostRoundRollsOn
        {
            get { return playableMode && !endAdOnLoss && (Redirect == StoreRedirect.EndOfFirstRound || Redirect == StoreRedirect.EnterRound3); }
        }

        /// <summary>The end card's Install button, the Download button, or a tap anywhere on the end card.</summary>
        public void OnInstallPressed()
        {
            if (fx != null) fx.Play(Sound.Click);
            StoreOpens++;
            StoreLink.Install();
        }

        /// <summary>The CTA: opens the store and shows the end card. The ad is over and play stops.</summary>
        public void OpenStoreAndEndCard(bool won, string tagline = null)
        {
            if (AdOver) return;
            AdOver = true;
            resultTimer = -1f;
            pointerDown = false;
            if (cannon != null) cannon.SetHolding(false);
            if (hud != null) { hud.HideHint(); hud.ShowEndCard(won, tagline); }
            OnInstallPressed();
            StoreLink.GameEnded();
        }

        /// <summary>A lost round in the ad: play stops and the end card shows with the loss line and DOWNLOAD. The store opens on the player's tap.</summary>
        public void ShowFailEndCard()
        {
            if (AdOver) return;
            AdOver = true;
            resultTimer = -1f;
            pointerDown = false;
            if (cannon != null) cannon.SetHolding(false);
            if (hud != null) { hud.HideHint(); hud.ShowEndCard(false, failTagline); }
            StoreLink.GameEnded();
        }

        // ------------------------------------------------------------ stages

        /// <summary>Puts each stage root at its place along the bridge, relative to the current one.</summary>
        void PlaceStages(float progress)
        {
            if (levels == null) return;
            for (int i = 0; i < levels.Length; i++)
            {
                float rel = i - LevelIndex - progress;
                bool visible = i == LevelIndex || (i == LevelIndex + 1 && stageTransitions);
                levels[i].gameObject.SetActive(visible);
                // The next round's line only shows once the bridge starts rolling it in.
                if (levels[i].rail != null) levels[i].rail.SetActive(i == LevelIndex || (visible && progress > 0f));
                Vector3 p = levels[i].transform.position;
                p.z = rel * stageDistance;
                levels[i].transform.position = p;
            }
            scrolled = (LevelIndex + progress) * stageDistance;
            if (scrollRoot != null)
            {
                Vector3 s = scrollRoot.position;
                s.z = -scrolled;
                scrollRoot.position = s;
            }
        }

        /// <summary>Shows a stage that is in view ahead in its starting state (without starting it).</summary>
        void PreviewLevel(Level lv)
        {
            if (lv.tower != null) ResetChain(lv.tower);
            if (lv.crates != null) for (int c = 0; c < lv.crates.Length; c++) lv.crates[c].ResetCrate();
            if (lv.sweepers != null) for (int s = 0; s < lv.sweepers.Length; s++) lv.sweepers[s].ResetSweeper();
            if (lv.tunnels != null) for (int t = 0; t < lv.tunnels.Length; t++) lv.tunnels[t].ResetTunnel();
        }

        void StartTransition()
        {
            transitionT = 0f;
            pointerDown = false;
            if (cannon != null) cannon.SetHolding(false);
            // The video's track is empty when the next stage rolls in: the crowd poofs away.
            if (crowd != null) crowd.KillAll();
            if (enemies != null) enemies.KillAll();
            HideBrutes();
            for (int c = 0; champions != null && c < champions.Length; c++) champions[c].Hide();
            if (fx != null) fx.Play(Sound.Whoosh, 1f, 0.9f);
        }

        void TickTransition(float dt)
        {
            float before = Smooth(transitionT / transitionTime);
            transitionT += dt;
            float k = Smooth(transitionT / transitionTime);
            if (cannon != null) cannon.Tick(dt, null, fx);
            if (crowd != null) crowd.Drift(dt, -(k - before) * stageDistance);
            if (cam != null) cam.fieldOfView = FittedFov + Mathf.Sin(Mathf.Clamp01(transitionT / transitionTime) * Mathf.PI) * transitionFovKick;
            // A trail of dust behind the wheels while the bridge rolls by, as in the video.
            trailTimer -= dt;
            if (fx != null && cannon != null && trailTimer <= 0f && (k - before) > 0.0005f)
            {
                trailTimer = 0.045f;
                Vector3 c = cannon.transform.position;
                fx.Dust(new Vector3(c.x - 0.55f, 0.12f, c.z - 0.5f), 1);
                fx.Dust(new Vector3(c.x + 0.55f, 0.12f, c.z - 0.5f), 1);
            }
            // Redirection 1: on the way from round 1 to round 2 the store opens with the end card.
            if (playableMode && Redirect == StoreRedirect.EndOfFirstRound && LevelIndex == 0 && !AdOver && transitionT >= round1CtaAt * transitionTime)
                OpenStoreAndEndCard(true, storeTagline);
            if (transitionT < transitionTime)
            {
                PlaceStages(k);
                return;
            }
            if (AdOver)
            {
                // The next round rolls into view behind the end card, but is not loaded or played.
                transitionT = transitionTime;
                PlaceStages(1f);
                if (cam != null) cam.fieldOfView = FittedFov;
                return;
            }
            transitionT = -1f;
            if (cam != null) cam.fieldOfView = FittedFov;
            carryCharge = true; // a cannon that won the round charged stays charged (and gold) into the next one
            LoadLevel(LevelIndex + 1);
            // Redirection 2: arriving on round 3 opens the store with the end card; round 3 is shown, not played.
            if (IsStoreStage && !storeStageWaitsForTap) OpenStoreAndEndCard(true, CurrentBoss != null ? bossTagline : storeTagline);
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ------------------------------------------------------------ crates

        /// <summary>A unit (or the champion) ran into a crate.</summary>
        public void OnCrateHit(Crate crate, Vector3 at)
        {
            bool broke = crate.Hit(1);
            if (fx != null)
            {
                fx.Sparks(at, new Color(1f, 0.86f, 0.3f), 1);
                fx.Play(Sound.TowerHit, 1.2f, 0.45f);
            }
            if (broke) OnCrateBroken(crate);
        }

        void OnCrateBroken(Crate crate)
        {
            CratesBroken++;
            shake = Mathf.Max(shake, 0.5f);
            Vector3 c = new Vector3((crate.MinX + crate.MaxX) * 0.5f, 0.6f, (crate.MinZ + crate.MaxZ) * 0.5f);
            if (fx != null)
            {
                fx.Play(crate.kind == Crate.Kind.Push ? Sound.WallLand : Sound.CrateBreak);
                fx.Dust(c, 14);
                fx.Sparks(c + Vector3.up, new Color(1f, 0.85f, 0.25f), 30);
                fx.Ring(new Vector3(c.x, 0.08f, c.z), new Color(1f, 0.9f, 0.4f, 0.9f), crate.width * 2.2f, 0.45f);
                if (crate.kind == Crate.Kind.Break) fx.Confetti(c + Vector3.up, 30);
            }
            if (crate.addCannons > 0 && cannon != null)
            {
                int added = 0;
                for (int k = 0; k < crate.addCannons; k++) if (cannon.AddCannon()) added++; else cannon.rateBonus = Mathf.Min(1.8f, cannon.rateBonus + 0.15f);
                if (hud != null) hud.Pop(cannon.transform.position + Vector3.up * 2.4f, "+" + crate.addCannons + " CANNON" + (crate.addCannons > 1 ? "S!" : "!"), new Color(0.55f, 1f, 0.35f), 1.3f);
                if (fx != null) { fx.Play(Sound.Upgrade, 1f, 1f); fx.Ring(cannon.transform.position + Vector3.up * 0.08f, new Color(0.45f, 1f, 0.4f, 0.95f), 6f, 0.5f); }
            }
            if (hud != null && crate.upgradeCannon) hud.Pop(c + Vector3.up * 2f, "UPGRADE!", new Color(0.55f, 1f, 0.35f), 1.2f);
            if (crate.upgradeCannon && cannon != null) crate.SendItemTo(cannon.transform.position + Vector3.up * 0.8f);
        }

        void OnUpgradeArrived(Crate crate)
        {
            if (cannon == null || !cannon.Upgrade()) return;
            shake = Mathf.Max(shake, 0.4f);
            if (fx != null)
            {
                fx.Play(Sound.Upgrade, 1f, 1f);
                fx.Sparks(cannon.transform.position + Vector3.up * 1.2f, new Color(0.4f, 1f, 0.4f), 26);
                fx.Ring(cannon.transform.position + Vector3.up * 0.08f, new Color(0.45f, 1f, 0.4f, 0.95f), 5f, 0.5f);
            }
            if (hud != null) hud.Pop(cannon.transform.position + Vector3.up * 2.2f, "DOUBLE SHOT!", new Color(0.55f, 1f, 0.35f), 1.1f);
        }

        /// <summary>The tower fires enemy units at a rate that climbs while the level goes on.</summary>
        void FireEnemies(float dt)
        {
            if (State != GameState.Playing || enemies == null || tower == null || tower.Destroyed || !tower.sendEnemies) return;
            enemyClock += dt;
            if (enemyClock < tower.firstShot) return;
            float rate = Mathf.Min(tower.maxShotsPerSecond, tower.shotsPerSecond + (enemyClock - tower.firstShot) * tower.rampPerSecond);
            enemyShotBank += rate * dt;
            while (enemyShotBank >= 1f)
            {
                enemyShotBank -= 1f;
                Vector2 at = SpawnTower().SpawnPoint;
                at.x += Random.Range(-0.5f, 0.5f) * tower.spread;
                FireEnemy(at);
            }

            // Brutes (V2): a big, slow enemy every few seconds.
            if (brutes != null && brutes.Length > 0 && tower.bruteFirst >= 0f && enemyClock >= tower.bruteFirst)
            {
                bruteTimer -= dt;
                if (bruteTimer <= 0f)
                {
                    bruteTimer = tower.bruteEvery;
                    SendBrute();
                }
            }

            // Squads: every few seconds a tight clump pours out down one line, which the player has to meet.
            if (tower.squadSize <= 0 || enemyClock < tower.squadFirst) return;
            squadTimer -= dt;
            if (squadTimer <= 0f)
            {
                squadTimer = tower.squadEvery;
                squadPending += tower.squadSize + SquadsSent * tower.squadGrowth;
                squadX = Random.Range(-0.5f, 0.5f) * tower.spread;
                SquadsSent++;
                if (fx != null) fx.Play(Sound.Wave, 1f, 0.8f);
            }
            if (squadPending <= 0) return;
            squadBank += tower.squadRate * dt;
            while (squadBank >= 1f && squadPending > 0)
            {
                squadBank -= 1f;
                squadPending--;
                Vector2 at = SpawnTower().SpawnPoint;
                at.x += squadX + Random.Range(-0.45f, 0.45f);
                FireEnemy(at);
            }
        }

        void FireEnemy(Vector2 at)
        {
            if (!enemies.Spawn(at, new Vector2(0f, -enemies.speed), 0, 0.6f, tower.launchHeight)) return;
            EnemyShots++;
            tower.OnShotFired();
            if (fx != null) fx.Play(Sound.EnemyShoot, 0.7f, 0.35f);
        }

        void Win()
        {
            State = GameState.Won;
            StoreLink.LevelWon(LevelIndex + 1);
            WinTime = PlayTime;
            pointerDown = false;
            if (cannon != null) cannon.SetHolding(false);
            Coins += tower != null ? tower.reward : 0;
            shake = 1f;
            resultTimer = 0f;
            if (enemies != null) enemies.KillAll();
            Vector3 tp = tower != null ? tower.transform.position : Vector3.zero;
            slowMo = slowMoTime;
            if (fx != null)
            {
                fx.Play(Sound.Boom);
                fx.Ring(new Vector3(tp.x, 0.1f, tp.z), new Color(1f, 0.75f, 0.3f, 0.95f), 11f, 0.7f);
                fx.Ring(new Vector3(tp.x, 0.12f, tp.z), new Color(1f, 1f, 1f, 0.8f), 6f, 0.45f);
                fx.Dust(tp + Vector3.up * 0.5f, 18);
                fx.Sparks(tp + Vector3.up * 2f, new Color(1f, 0.7f, 0.2f), 30);
                fx.Confetti(tp + Vector3.up * 2f, 70);
                fx.Confetti(new Vector3(-trackHalfWidth, 0.5f, tp.z - 12f), 40);
                fx.Confetti(new Vector3(trackHalfWidth, 0.5f, tp.z - 12f), 40);
            }
            if (hud != null && tower != null && tower.reward > 0) hud.ShowRewardPopup(tower.reward, tp + Vector3.up * 3f);
            if (onLevelComplete != null) onLevelComplete.Invoke();
        }

        void Lose()
        {
            State = GameState.Lost;
            StoreLink.LevelFailed(LevelIndex + 1);
            pointerDown = false;
            if (cannon != null) cannon.SetHolding(false);
            shake = 0.8f;
            resultTimer = 0f;
            if (onLevelFailed != null) onLevelFailed.Invoke();
        }

        // ------------------------------------------------------------ events from the pieces

        public void OnEnemyBreach()
        {
            if (State != GameState.Playing && State != GameState.Ready) return;
            Breaches++;
            shake = Mathf.Max(shake, 0.5f);
            if (fx != null && cannon != null)
            {
                fx.Puff(cannon.transform.position + Vector3.up * 0.6f, new Color(1f, 0.35f, 0.3f), 10);
                fx.Play(Sound.TowerHit, 0.6f);
            }
            if (hud != null)
            {
                hud.SetBase(Mathf.Max(0, breachesToLose - Breaches), breachesToLose);
                hud.FlashDanger();
            }
            if (Breaches >= breachesToLose) Lose();
        }

        public void OnBarrierOpened(PushBarrier barrier)
        {
            shake = Mathf.Max(shake, 0.45f);
            if (fx != null)
            {
                fx.Play(Sound.WallBreak);
                fx.DustLine(new Vector3(barrier.MinX, 0.3f, barrier.FrontZ), new Vector3(barrier.MaxX, 0.3f, barrier.FrontZ), 2);
            }
        }

        void OnBarrierLanded(PushBarrier barrier)
        {
            shake = Mathf.Max(shake, 0.7f);
            if (enemies != null) enemies.KillInBox(barrier.MinX, barrier.MaxX, barrier.FrontZ, barrier.BackZ + barrier.height);
            if (fx != null)
            {
                fx.Play(Sound.WallLand);
                float z = barrier.BackZ + barrier.height;
                fx.DustLine(new Vector3(barrier.MinX, 0.4f, z), new Vector3(barrier.MaxX, 0.4f, z), 3);
            }
        }

        public void OnTowerHit(Vector3 at)
        {
            if (fx == null) return;
            fx.Sparks(at, new Color(1f, 0.85f, 0.4f), 2);
            fx.Puff(at, crowd != null ? crowd.fxColor : Color.cyan, 2);
            fx.Puff(at, Color.white, 1);
            fx.Play(Sound.TowerHit, 1f, 0.7f);
        }

        public void OnGateCopy(Gate gate, Vector3 at)
        {
            int gi = System.Array.IndexOf(gates, gate);
            if (hud != null && gi >= 0 && gi < gateCalled.Length && !gateCalled[gi])
            {
                gateCalled[gi] = true;
                hud.Pop(gate.transform.position + Vector3.up * 1.8f, "x" + gate.multiplier + "!", new Color(0.55f, 0.95f, 1f), 1f);
                if (fx != null) fx.Play(Sound.Pop, 1f, 0.9f);
            }
            if (fx == null) return;
            fx.Sparks(at, new Color(0.5f, 0.95f, 1f), 3);
            fx.Play(Sound.Gate, 0.85f + gate.multiplier * 0.1f, 0.6f);
        }

        public void OnClash(Vector3 at, Color a, Color b)
        {
            if (fx == null) return;
            fx.Puff(at, Color.white, 2);
            fx.Puff(at, a, 2);
            fx.Puff(at, b, 2);
            fx.Play(Sound.Clash, 1f, 0.7f);
        }

        /// <summary>An enemy ran down through a gate and was copied.</summary>
        public void OnEnemyGateCopy(Gate gate, Vector3 at)
        {
            if (fx == null) return;
            fx.Sparks(at, new Color(1f, 0.45f, 0.4f), 2);
            fx.Play(Sound.Gate, 0.7f + gate.multiplier * 0.05f, 0.35f);
        }

        /// <summary>A Champion ran through a gate: send out copies of it from the pool.</summary>
        public void OnChampionGate(Champion source, Gate gate)
        {
            if (!gatesMultiplyChampions || gate.multiplier <= 1) return;
            int made = 0;
            for (int c = 0; c < champions.Length && made < gate.multiplier - 1; c++)
            {
                if (champions[c].Active) continue;
                int step = made / 2 + 1;
                float side = (made % 2 == 0 ? 1f : -1f) * step * 1.1f;
                Vector2 at = source.Position + new Vector2(side, -0.2f);
                at.x = Mathf.Clamp(at.x, -trackHalfWidth + 0.8f, trackHalfWidth - 0.8f);
                champions[c].LaunchCopy(at, source.Velocity, source.PassedGates);
                made++;
            }
            if (made == 0) return;
            ChampionsLaunched += made;
            shake = Mathf.Max(shake, 0.35f);
            Vector3 p = new Vector3(source.Position.x, 1.2f, source.Position.y);
            if (hud != null) hud.Pop(gate.transform.position + Vector3.up * 2.4f, "x" + gate.multiplier + " CHAMPION!", new Color(1f, 0.85f, 0.25f), 1.1f);
            if (fx != null)
            {
                fx.Sparks(p, new Color(1f, 0.85f, 0.25f), 16);
                fx.Ring(new Vector3(p.x, 0.1f, p.z), new Color(1f, 0.85f, 0.3f, 0.9f), 4f, 0.4f);
                fx.Play(Sound.Pop, 0.8f, 1f);
            }
        }

        public void OnUnitKnockedOut(Vector3 at, Color color)
        {
            if (fx != null) fx.Puff(at, color, 4);
        }

        void SendBrute()
        {
            for (int b = 0; b < brutes.Length; b++)
            {
                if (brutes[b] == null || brutes[b].Active) continue;
                EnemyTower from = BruteTower();
                if (from == null) return; // the base that sends the big ones is down
                Vector2 at = from.SpawnPoint;
                at.x = Mathf.Clamp(at.x + Random.Range(-0.5f, 0.5f) * tower.spread, -trackHalfWidth + 1f, trackHalfWidth - 1f);
                brutes[b].Launch(at, tower.bruteHp);
                BrutesSent++;
                if (fx != null)
                {
                    fx.Ring(new Vector3(at.x, 0.06f, at.y), brutes[b].fxColor, 3f, 0.45f);
                    fx.Play(Sound.Wave, 0.8f, 0.6f);
                }
                tower.OnShotFired();
                return;
            }
        }

        void HideBrutes()
        {
            for (int b = 0; brutes != null && b < brutes.Length; b++) if (brutes[b] != null) brutes[b].Hide();
        }

        /// <summary>Active Brutes (for tests and the recorder).</summary>
        public int ActiveBrutes { get { int n = 0; for (int b = 0; brutes != null && b < brutes.Length; b++) if (brutes[b] != null && brutes[b].Active) n++; return n; } }

        public void OnBruteHit(Vector3 at, int knocked)
        {
            if (fx == null) return;
            fx.Sparks(at, new Color(0.75f, 0.45f, 1f), 1 + knocked);
            fx.Play(Sound.Clash, 0.6f, 0.75f);
        }

        public void OnBruteDown(Brute b)
        {
            shake = Mathf.Max(shake, 0.35f);
            if (fx == null) return;
            Vector3 at = b.transform.position + Vector3.up * 1.2f;
            fx.Puff(at, b.fxColor, 18);
            fx.Ring(new Vector3(at.x, 0.06f, at.z), b.fxColor, 3.4f, 0.4f);
            fx.Play(Sound.Pop, 1f, 0.7f);
        }

        public void OnBruteBreach(Vector3 at)
        {
            shake = Mathf.Max(shake, 0.7f);
            if (fx != null) fx.Puff(at, new Color(0.6f, 0.25f, 0.85f), 16);
        }

        public void OnChampionStomp(Vector3 at, int knocked)
        {
            if (fx == null) return;
            fx.Sparks(at, new Color(1f, 0.85f, 0.25f), 2 + knocked);
            fx.Play(Sound.ChampionStomp, 0.7f, 0.8f);
        }

        public void OnChampionHitTower(Vector3 at)
        {
            shake = Mathf.Max(shake, 0.6f);
            if (fx == null) return;
            fx.Sparks(at, new Color(1f, 0.85f, 0.25f), 25);
            fx.Dust(at, 8);
            fx.Ring(new Vector3(at.x, 0.1f, at.z), new Color(1f, 0.85f, 0.3f, 0.9f), 4.5f, 0.4f);
            fx.Play(Sound.WallLand, 1.1f);
        }

        void OnBossLanded(Boss boss)
        {
            shake = Mathf.Max(shake, 1f);
            Vector3 at = boss.transform.position;
            if (fx == null) return;
            fx.Play(Sound.BossLand, 0.6f, 1f);
            fx.Ring(new Vector3(at.x, 0.1f, at.z), new Color(1f, 0.55f, 0.35f, 0.95f), 14f, 0.7f);
            fx.Ring(new Vector3(at.x, 0.12f, at.z), new Color(1f, 1f, 1f, 0.8f), 8f, 0.45f);
            fx.DustLine(at + new Vector3(-3.5f, 0.3f, -1f), at + new Vector3(3.5f, 0.3f, -1f), 2);
            fx.Dust(at + Vector3.up * 0.4f, 16);
        }

        void OnBossRoar(Boss boss)
        {
            shake = Mathf.Max(shake, 0.7f);
            if (fx != null) fx.Play(Sound.BossRoar, 1f, 1f);
            if (hud != null) hud.ShowBossBanner();
        }

        public float GroundHeight(Vector2 p)
        {
            float h = 0f;
            for (int b = 0; b < barriers.Length; b++) h = Mathf.Max(h, barriers[b].GroundHeight(p));
            return h;
        }

        public int[] PushCountsBuffer(int n)
        {
            if (pushBuffer.Length < n) pushBuffer = new int[n];
            return pushBuffer;
        }

        // ------------------------------------------------------------ camera

        /// <summary>
        /// Places the camera at a fixed angle, as close as it can be while the whole track (cannon to
        /// tower) fits on screen. Re-runs when the screen size changes.
        /// </summary>
        public void FitCamera()
        {
            if (cam == null) return;
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            cam.fieldOfView = cameraFov;
            cam.transform.rotation = Quaternion.Euler(cameraPitch, 0f, 0f);

            float cannonZ = cannon != null ? cannon.transform.position.z : trackStartZ + 1f;
            if (referenceFraming)
            {
                // Keep the reference's horizontal view on screens narrower than it.
                float aspect = cam.pixelHeight > 0 ? (float)cam.pixelWidth / cam.pixelHeight : referenceAspect;
                if (aspect < referenceAspect)
                    cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(cameraFov * 0.5f * Mathf.Deg2Rad) * referenceAspect / aspect) * Mathf.Rad2Deg;
                cam.transform.position = new Vector3(0f, cameraHeight, cannonZ - cameraBack);
                FittedFov = cam.fieldOfView;
                camHome = cam.transform.position;
                MeasureDrag(cannonZ);
                return;
            }
            float towerZ = tower != null ? tower.transform.position.z : trackEndZ;
            Vector3[] points =
            {
                new Vector3(-trackHalfWidth, 0f, cannonZ - 1.2f),
                new Vector3(trackHalfWidth, 0f, cannonZ - 1.2f),
                new Vector3(-trackHalfWidth, 0f, trackEndZ + viewAhead),
                new Vector3(trackHalfWidth, 0f, trackEndZ + viewAhead),
                new Vector3(0f, 7.2f, towerZ),
            };

            float lo = 2f, hi = 400f;
            for (int it = 0; it < 32; it++)
            {
                float mid = (lo + hi) * 0.5f;
                if (PlaceCamera(mid, points)) hi = mid;
                else lo = mid;
            }
            PlaceCamera(hi, points);
            camHome = cam.transform.position;
            FittedFov = cam.fieldOfView;
            MeasureDrag(cannonZ);
        }

        /// <summary>How many world units the cannon moves per screen pixel of drag, measured at its depth.</summary>
        void MeasureDrag(float cannonZ)
        {
            Vector3 c = new Vector3(0f, 0f, cannonZ);
            Vector3 sc = cam.WorldToScreenPoint(c);
            float x0 = ScreenToGroundX(new Vector2(sc.x, sc.y));
            float x1 = ScreenToGroundX(new Vector2(sc.x + 100f, sc.y));
            if (Mathf.Abs(x1 - x0) > 0.0001f) worldPerPixel = (x1 - x0) / 100f;
        }

        bool PlaceCamera(float dist, Vector3[] points)
        {
            Vector3 fwd = cam.transform.forward;
            Vector3 bottom = points[0];
            // Slide the camera along Z until the near edge of the track sits on the bottom margin.
            float zLo = bottom.z - 5f, zHi = trackEndZ + viewAhead + 50f;
            for (int it = 0; it < 32; it++)
            {
                float z = (zLo + zHi) * 0.5f;
                cam.transform.position = new Vector3(0f, 0f, z) - fwd * dist;
                Vector3 v = cam.WorldToViewportPoint(bottom);
                bool below = v.z <= 0f || v.y < bottomMargin;
                if (below) zHi = z;
                else zLo = z;
            }
            cam.transform.position = new Vector3(0f, 0f, zLo) - fwd * dist;
            for (int k = 0; k < points.Length; k++)
            {
                Vector3 v = cam.WorldToViewportPoint(points[k]);
                if (v.z <= 0f) return false;
                if (v.x < sideMargin || v.x > 1f - sideMargin) return false;
                if (v.y > 1f - topMargin || v.y < bottomMargin - 0.001f) return false;
            }
            return true;
        }

        float ScreenToGroundX(Vector2 screen)
        {
            Ray ray = cam.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.y) < 0.0001f) return 0f;
            float t = -ray.origin.y / ray.direction.y;
            return ray.origin.x + ray.direction.x * t;
        }
    }
}
