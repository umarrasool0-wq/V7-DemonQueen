using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// A big, slow, powerful enemy (V2). It walks down the track toward the cannon; every player mob that
    /// touches it is knocked out and costs it one hit point. A Champion knocks it out at once. If it reaches
    /// the cannon it counts as <see cref="breachCost"/> enemies breaking through. A few are pooled by CrowdGame;
    /// the tower sends them (EnemyTower.bruteFirst / bruteEvery / bruteHp).
    /// </summary>
    public class Brute : MonoBehaviour
    {
        [Tooltip("Size of the Brute for collisions.")]
        public float radius = 0.85f;
        [Tooltip("Walking speed (normal enemies run at about 4.4).")]
        public float speed = 1.9f;
        [Tooltip("Breaches counted when it reaches the cannon.")]
        public int breachCost = 2;
        [Tooltip("How big it looks compared to a normal unit.")]
        public float visualScale = 2.5f;

        [Header("Look (set up by the scene builder)")]
        public MeshFilter meshFilter;
        public Mesh[] runFrames;
        public float bobSpeed = 7f;
        public Color fxColor = new Color(0.6f, 0.25f, 0.85f);
        [Tooltip("The HP bar's fill (scaled along X from the left).")]
        public Transform hpFill;
        [Tooltip("The HP bar root, turned to the camera.")]
        public Transform hpBar;

        public bool Active { get; private set; }
        public Vector2 Position { get { return pos; } }
        public int HitPoints { get; private set; }
        public int MaxHitPoints { get; private set; }

        Vector2 pos;
        float age;
        float dying = -1f;
        float pop;
        float hurt;
        int frame = -1;
        float aimX;

        public void Hide()
        {
            Active = false;
            dying = -1f;
            gameObject.SetActive(false);
        }

        public void Launch(Vector2 at, int hp)
        {
            Active = true;
            pos = at;
            aimX = at.x;
            age = 0f;
            dying = -1f;
            pop = 0.2f;
            hurt = 0f;
            HitPoints = Mathf.Max(1, hp);
            MaxHitPoints = HitPoints;
            frame = -1;
            gameObject.SetActive(true);
            UpdateBar();
            Place(0f);
        }

        /// <summary>Knocked out by a Champion or anything else.</summary>
        public void KnockOut(CrowdGame game)
        {
            if (!Active || dying >= 0f) return;
            HitPoints = 0;
            dying = 0f;
            if (game != null) game.OnBruteDown(this);
        }

        public void Tick(float dt, CrowdGame game)
        {
            if (!Active) return;
            if (dying >= 0f)
            {
                dying += dt;
                float k = dying / 0.35f;
                if (k >= 1f) { Hide(); return; }
                transform.localScale = Vector3.one * visualScale * (1f - k) * (1f + k * 0.6f);
                return;
            }
            age += dt;

            // Walk toward the cannon, drifting toward its lane a little so the player has to meet it.
            if (game.cannon != null) aimX = Mathf.MoveTowards(aimX, game.cannon.X, dt * 0.35f);
            Vector2 from = pos;
            pos.y -= speed * dt;
            pos.x = Mathf.MoveTowards(pos.x, aimX, dt * 0.5f);
            float hw = game.trackHalfWidth - radius;
            pos.x = Mathf.Clamp(pos.x, -hw, hw);
            Wall[] walls = game.walls;
            for (int w = 0; walls != null && w < walls.Length; w++)
            {
                if (walls[w] == null || !walls[w].isActiveAndEnabled) continue;
                Crowd.PushOutOfBox(ref pos, from, walls[w].MinX, walls[w].MaxX, walls[w].MinZ, walls[w].MaxZ, radius, true, 0, walls[w].slideBias);
            }

            Crate[] crates = game.crates;
            for (int c = 0; crates != null && c < crates.Length; c++)
            {
                Crate cr = crates[c];
                if (cr == null || !cr.Solid) continue;
                Crowd.PushOutOfBox(ref pos, from, cr.MinX, cr.MaxX, cr.MinZ, cr.MaxZ, radius, true, 0);
            }

            // Player mobs that touch it are knocked out; each costs it a hit point.
            if (game.crowd != null)
            {
                int k = game.crowd.KillInCircle(pos, radius + game.crowd.radius, HitPoints);
                if (k > 0)
                {
                    HitPoints -= k;
                    hurt = 1f;
                    game.OnBruteHit(new Vector3(pos.x, 1.2f, pos.y), k);
                    UpdateBar();
                }
            }
            // A Champion flattens it.
            Champion[] champs = game.champions;
            for (int c = 0; champs != null && c < champs.Length; c++)
            {
                Champion ch = champs[c];
                if (ch == null || !ch.Active) continue;
                float r = ch.radius + radius;
                if ((ch.Position - pos).sqrMagnitude < r * r) { KnockOut(game); return; }
            }
            if (HitPoints <= 0) { KnockOut(game); return; }

            if (pos.y <= game.BreachZ)
            {
                for (int i = 0; i < breachCost; i++) game.OnEnemyBreach();
                game.OnBruteBreach(new Vector3(pos.x, 1f, pos.y));
                dying = 0f;
                return;
            }
            Place(dt);
        }

        void Place(float dt)
        {
            if (pop < 1f) pop = Mathf.Min(1f, pop + dt * 3f);
            hurt = Mathf.Max(0f, hurt - dt * 5f);
            float cycle = age * bobSpeed;
            float bob = Mathf.Abs(Mathf.Sin(cycle)) * 0.18f;
            transform.position = new Vector3(pos.x, bob, pos.y);
            transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -1f));
            float squash = 1f + Mathf.Cos(cycle * 2f) * 0.04f + hurt * 0.08f;
            float s = visualScale * pop;
            transform.localScale = new Vector3(s / Mathf.Sqrt(squash), s * squash, s / Mathf.Sqrt(squash));
            if (meshFilter != null && runFrames != null && runFrames.Length > 0)
            {
                int n = runFrames.Length;
                int f = (int)(cycle / 6.2831853f * n) % n;
                if (f != frame) { frame = f; meshFilter.sharedMesh = runFrames[f]; }
            }
            if (hpBar != null)
            {
                // Keep the bar the same size whatever the body's scale, above its head, facing the camera.
                hpBar.localScale = Vector3.one / Mathf.Max(0.01f, s);
                Camera cam = Camera.main;
                if (cam != null) hpBar.rotation = cam.transform.rotation;
            }
        }

        void UpdateBar()
        {
            if (hpFill == null) return;
            float k = MaxHitPoints > 0 ? Mathf.Clamp01((float)HitPoints / MaxHitPoints) : 0f;
            Vector3 sc = hpFill.localScale;
            sc.x = Mathf.Max(0.0001f, k);
            hpFill.localScale = sc;
            Vector3 p = hpFill.localPosition;
            p.x = -0.5f * (1f - k);
            hpFill.localPosition = p;
        }
    }
}
