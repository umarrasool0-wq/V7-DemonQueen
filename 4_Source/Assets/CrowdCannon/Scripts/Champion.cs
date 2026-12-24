using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// The giant unit the cannon fires when its charge meter is full. It stomps up the track,
    /// knocking out every enemy it touches (each one costs it a hit point), shoves your own units
    /// aside, pushes on a barrier like a crowd of <see cref="pushWeight"/> units, and hits the tower
    /// for <see cref="towerDamage"/>. A few are pooled by CrowdGame.
    /// </summary>
    public class Champion : MonoBehaviour
    {
        [Tooltip("Size of the Champion for collisions.")]
        public float radius = 0.8f;
        [Tooltip("Running speed of the Champion.")]
        public float speed = 4.6f;
        [Tooltip("Enemies it can knock out before it falls.")]
        public int hitPoints = 30;
        [Tooltip("Damage the Champion does to the tower when it reaches it.")]
        public int towerDamage = 300;
        [Tooltip("How many units it counts as when pushing a barrier.")]
        public int pushWeight = 15;
        [Tooltip("How big the Champion looks compared to a normal unit.")]
        public float visualScale = 3.4f;
        [Tooltip("How quickly the Champion gets up to speed after launch.")]
        public float acceleration = 4f;
        [Tooltip("Seconds per count the champion takes off a crate it leans on (each costs one hit point).")]
        public float crateHitInterval = 0.04f;
        float crateTimer;

        [Header("Look (set up by the scene builder)")]
        public MeshFilter meshFilter;
        public Mesh[] runFrames;
        [Tooltip("Speed of the Champion's running bounce.")]
        public float bobSpeed = 9f;
        [Tooltip("Colour of the Champion's effects (launch ring, sparks).")]
        public Color fxColor = new Color(1f, 0.85f, 0.2f);

        public bool Active { get; private set; }
        public Vector2 Position { get { return pos; } }
        public int HitPointsLeft { get; private set; }
        public int Knocked { get; private set; }

        Vector2 pos;
        Vector2 vel;
        float age;
        float dying = -1f;
        float pop;
        int frame = -1;
        int gateMask;

        public void Hide()
        {
            Active = false;
            dying = -1f;
            gameObject.SetActive(false);
        }

        public void Launch(Vector2 at, float muzzleSpeed)
        {
            Active = true;
            pos = at;
            vel = new Vector2(0f, muzzleSpeed);
            age = 0f;
            dying = -1f;
            pop = 0.3f;
            HitPointsLeft = hitPoints;
            Knocked = 0;
            frame = -1;
            gateMask = 0;
            gameObject.SetActive(true);
        }

        /// <summary>A copy made by a gate: starts where the original is, already past its gates.</summary>
        public void LaunchCopy(Vector2 at, Vector2 velocity, int passedGates)
        {
            Launch(at, 0f);
            vel = velocity;
            gateMask = passedGates;
            pop = 0.35f;
        }

        public int PassedGates { get { return gateMask; } }
        public Vector2 Velocity { get { return vel; } }

        /// <summary>Moves, fights and animates. Returns the barrier push weight this frame per barrier.</summary>
        public void Tick(float dt, CrowdGame game, int[] pushing)
        {
            if (!Active) return;
            if (dying >= 0f)
            {
                dying += dt;
                float k = dying / 0.3f;
                if (k >= 1f)
                {
                    Hide();
                    return;
                }
                transform.localScale = Vector3.one * visualScale * (1f - k) * (1f + k * 0.5f);
                return;
            }

            age += dt;
            EnemyTower tower = game.tower;
            bool towerAlive = tower != null && !tower.Destroyed;
            Vector2 desired = new Vector2(0f, speed);
            if (towerAlive && pos.y > game.TowerApproachZ)
            {
                Vector2 to = tower.Position - pos;
                if (to.sqrMagnitude > 0.0001f) desired = to.normalized * speed;
            }
            vel += (desired - vel) * (1f - Mathf.Exp(-acceleration * dt));
            Vector2 from = pos;
            pos += vel * dt;

            float hw = game.trackHalfWidth - radius;
            pos.x = Mathf.Clamp(pos.x, -hw, hw);
            pos.y = Mathf.Clamp(pos.y, game.trackStartZ, game.trackEndZ - radius);
            Wall[] walls = game.walls;
            for (int w = 0; walls != null && w < walls.Length; w++)
            {
                if (walls[w] == null || !walls[w].isActiveAndEnabled) continue;
                Crowd.PushOutOfBox(ref pos, from, walls[w].MinX, walls[w].MaxX, walls[w].MinZ, walls[w].MaxZ, radius, walls[w].slideAroundEnds, 0, walls[w].slideBias);
            }
            PushBarrier[] barriers = game.barriers;
            for (int b = 0; barriers != null && b < barriers.Length; b++)
            {
                PushBarrier bar = barriers[b];
                if (bar == null || bar.IsOpen) continue;
                Crowd.PushOutOfBox(ref pos, from, bar.MinX, bar.MaxX, bar.FrontZ, bar.BackZ, radius, false, 0);
                if (pushing != null && b < pushing.Length && bar.InZone(pos)) pushing[b] += pushWeight;
            }

            // Gates copy the champion as they copy mobs.
            Gate[] gates = game.gates;
            for (int g = 0; gates != null && g < gates.Length; g++)
            {
                Gate gate = gates[g];
                if (gate == null || gate.Kills) continue;
                int bit = 1 << gate.index;
                if ((gateMask & bit) != 0 || !gate.Contains(pos)) continue;
                gateMask |= bit;
                gate.OnUnitPassed();
                game.OnChampionGate(this, gate);
            }

            Sweeper[] sweepers = game.sweepers;
            for (int si = 0; sweepers != null && si < sweepers.Length; si++) if (sweepers[si] != null) sweepers[si].Collide(ref pos, from, radius);

            // Crates: the champion leans on them and counts them down quickly while it lasts.
            Crate[] crates = game.crates;
            for (int c = 0; crates != null && c < crates.Length; c++)
            {
                Crate crate = crates[c];
                if (crate == null || !crate.Solid) continue;
                if (!Crowd.PushOutOfBox(ref pos, from, crate.MinX, crate.MaxX, crate.MinZ, crate.MaxZ, radius, false, 0)) continue;
                crateTimer += dt;
                while (crateTimer >= crateHitInterval && HitPointsLeft > 0 && crate.Solid)
                {
                    crateTimer -= crateHitInterval;
                    HitPointsLeft--;
                    game.OnCrateHit(crate, new Vector3(pos.x, 1.2f, pos.y));
                }
            }

            // Stomp enemies, shove friends.
            if (game.enemies != null && HitPointsLeft > 0)
            {
                int k = game.enemies.KillInCircle(pos, radius + game.enemies.radius, HitPointsLeft);
                if (k > 0)
                {
                    HitPointsLeft -= k;
                    Knocked += k;
                    game.OnChampionStomp(new Vector3(pos.x, 0.6f, pos.y), k);
                }
            }
            if (game.crowd != null) game.crowd.PushOutOfCircle(pos, radius);

            if (towerAlive && (pos - tower.Position).sqrMagnitude < (tower.radius + radius) * (tower.radius + radius))
            {
                tower.Damage(towerDamage);
                game.OnChampionHitTower(new Vector3(pos.x, 1.5f, pos.y));
                dying = 0f;
                return;
            }
            if (HitPointsLeft <= 0)
            {
                game.OnUnitKnockedOut(new Vector3(pos.x, 1f, pos.y), fxColor);
                dying = 0f;
                return;
            }

            // Look
            if (pop < 1f) pop = Mathf.Min(1f, pop + dt * 4f);
            float cycle = age * bobSpeed;
            float bob = Mathf.Abs(Mathf.Sin(cycle)) * 0.25f;
            transform.position = new Vector3(pos.x, game.GroundHeight(pos) + bob, pos.y);
            if (vel.sqrMagnitude > 0.04f) transform.rotation = Quaternion.LookRotation(new Vector3(vel.x, 0f, vel.y));
            float squash = 1f + Mathf.Cos(cycle * 2f) * 0.05f;
            float s = visualScale * pop;
            transform.localScale = new Vector3(s / Mathf.Sqrt(squash), s * squash, s / Mathf.Sqrt(squash));
            if (meshFilter != null && runFrames != null && runFrames.Length > 0)
            {
                int n = runFrames.Length;
                int f = (int)(cycle / 6.2831853f * n) % n;
                if (f != frame)
                {
                    frame = f;
                    meshFilter.sharedMesh = runFrames[f];
                }
            }
        }
    }
}
