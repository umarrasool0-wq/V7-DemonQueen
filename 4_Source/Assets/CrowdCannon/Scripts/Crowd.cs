using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// Runs one team's army without Unity physics, so hundreds of units stay cheap enough for a
    /// playable ad. Every unit is a circle on the ground (X, Z).
    /// Player units run up the track, multiply when they first run through a gate, pile up against a
    /// closed push barrier and dive into the tower. Enemy units run down the track at the cannon.
    /// Both teams push neighbours apart (a spatial grid keeps that fast) and can't pass walls; when a
    /// player unit touches an enemy, both are knocked out (see <see cref="Clash"/>).
    /// Units are pooled GameObjects made from <see cref="unitPrefab"/>; swap that prefab for your own
    /// character. If <see cref="runFrames"/> is set, each unit flips through those meshes as a run cycle.
    /// </summary>
    public class Crowd : MonoBehaviour
    {
        public enum Team { Player, Enemy }

        [Tooltip("Player (blue, runs up the bridge) or Enemy (red, runs down).")]
        public Team team = Team.Player;
        public GameObject unitPrefab;
        [Tooltip("Most units alive at once. Gates stop copying units at this limit.")]
        public int maxUnits = 500;
        [Tooltip("Units created up front, so the first shots don't stall.")]
        public int prewarm = 120;

        [Header("Movement")]
        [Tooltip("Size of one unit for collisions. Smaller packs the crowd tighter.")]
        public float radius = 0.22f;
        [Tooltip("Running speed in world units per second.")]
        public float speed = 7f;
        [Tooltip("How quickly units turn and settle to run speed (per second).")]
        public float acceleration = 6f;
        [Tooltip("How strongly overlapping units push apart, 0 to 1.")]
        public float separation = 0.7f;
        [Tooltip("Crowd push-apart passes per frame. More is smoother but costs CPU.")]
        public int solverIterations = 2;

        [Header("Combat")]
        [Tooltip("Damage one unit does to the tower (or the cannon's base) when it reaches it.")]
        public int damagePerUnit = 10;

        [Header("Gate copies")]
        [Tooltip("Sideways gap between a unit and its copies.")]
        public float cloneSpread = 0.4f;

        [Header("Look")]
        [Tooltip("Run-cycle meshes, played in a loop. Leave empty to keep the prefab's own mesh.")]
        public Mesh[] runFrames;
        [Tooltip("How high units bounce while running.")]
        public float bobHeight = 0.1f;
        [Tooltip("Steps per second times 2 pi / 2: also drives the run cycle.")]
        public float bobSpeed = 15f;
        [Tooltip("How far units lean forward while running (degrees).")]
        public float lean = 8f;
        [Tooltip("Seconds a unit takes to pop and vanish.")]
        public float deathTime = 0.16f;
        [Tooltip("Seconds a new unit takes to pop up to full size (with a small overshoot).")]
        public float popTime = 0.28f;
        [Tooltip("Colour of the puff when a unit is knocked out.")]
        public Color fxColor = new Color(0.2f, 0.55f, 1f);

        public int ActiveCount { get { return activeCount; } }
        public int TotalSpawned { get; private set; }
        public int CopiesMade { get; private set; }
        public int CappedSpawns { get; private set; }
        public int HitsOnTower { get; private set; }
        public int PeakCount { get; private set; }
        public int Knockouts { get; private set; }

        CrowdGame game;
        bool ready;

        Vector2[] pos;
        Vector2[] diveTarget;
        Vector2[] prev; // position at the start of the frame, so walls push units back the way they came
        Vector2[] vel;
        int[] gateMask;
        float[] dying;
        bool[] diveToTower;
        float[] phase;
        float[] age;
        float[] pop;
        float[] lift;
        Transform[] tr;
        MeshFilter[] mf;
        int[] frameOf;
        int[] active;
        int activeCount;
        int[] freeList;
        int freeCount;

        int[] cellHead;
        int[] cellNext;
        int cols;
        int rows;
        float cell;
        float gridMinX;
        float gridMinZ;

        bool IsPlayer { get { return team == Team.Player; } }

        public void Init(CrowdGame owner)
        {
            game = owner;
            if (ready && pos != null && pos.Length == maxUnits)
            {
                Clear();
                return;
            }

            pos = new Vector2[maxUnits];
            prev = new Vector2[maxUnits];
            diveTarget = new Vector2[maxUnits];
            vel = new Vector2[maxUnits];
            gateMask = new int[maxUnits];
            dying = new float[maxUnits];
            diveToTower = new bool[maxUnits];
            phase = new float[maxUnits];
            age = new float[maxUnits];
            pop = new float[maxUnits];
            lift = new float[maxUnits];
            tr = new Transform[maxUnits];
            mf = new MeshFilter[maxUnits];
            frameOf = new int[maxUnits];
            active = new int[maxUnits];
            freeList = new int[maxUnits];
            cellNext = new int[maxUnits];

            // Units already under this object (from an earlier Init) are reused.
            int existing = 0;
            for (int c = 0; c < transform.childCount && existing < maxUnits; c++)
            {
                tr[existing] = transform.GetChild(c);
                mf[existing] = tr[existing].GetComponent<MeshFilter>();
                tr[existing].gameObject.SetActive(false);
                existing++;
            }
            for (int i = existing; i < Mathf.Min(prewarm, maxUnits); i++) MakeUnit(i);

            cell = Mathf.Max(0.1f, radius * 2f);
            gridMinX = -game.trackHalfWidth - 1f;
            gridMinZ = game.trackStartZ - 1f;
            cols = Mathf.CeilToInt((game.trackHalfWidth * 2f + 2f) / cell) + 1;
            rows = Mathf.CeilToInt((game.trackEndZ - game.trackStartZ + 2f) / cell) + 1;
            cellHead = new int[cols * rows];

            ready = true;
            Clear();
        }

        void MakeUnit(int i)
        {
            GameObject go = unitPrefab != null ? Instantiate(unitPrefab, transform) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = (IsPlayer ? "Unit " : "Enemy ") + i;
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            tr[i] = go.transform;
            mf[i] = go.GetComponent<MeshFilter>();
        }

        /// <summary>Removes every unit at once (no effects).</summary>
        public void Clear()
        {
            if (!ready) return;
            for (int k = 0; k < activeCount; k++)
            {
                Transform t = tr[active[k]];
                if (t != null) t.gameObject.SetActive(false);
            }
            activeCount = 0;
            freeCount = 0;
            for (int i = maxUnits - 1; i >= 0; i--) freeList[freeCount++] = i;
            TotalSpawned = 0;
            CopiesMade = 0;
            CappedSpawns = 0;
            HitsOnTower = 0;
            PeakCount = 0;
            Knockouts = 0;
        }

        /// <summary>Adds a unit. Returns false when the army is at <see cref="maxUnits"/>.</summary>
        public bool Spawn(Vector2 at, Vector2 velocity, int passedGates, float startScale)
        {
            return Spawn(at, velocity, passedGates, startScale, 0f);
        }

        /// <summary>As Spawn, starting <paramref name="startHeight"/> up in the air and hopping down to the ground.</summary>
        public bool Spawn(Vector2 at, Vector2 velocity, int passedGates, float startScale, float startHeight)
        {
            if (!ready) return false;
            if (freeCount == 0)
            {
                CappedSpawns++;
                return false;
            }
            int i = freeList[--freeCount];
            if (tr[i] == null) MakeUnit(i);
            pos[i] = at;
            prev[i] = at;
            vel[i] = velocity;
            gateMask[i] = passedGates;
            dying[i] = -1f;
            diveToTower[i] = false;
            phase[i] = Random.value * 6.283f;
            age[i] = 0f;
            pop[i] = startScale;
            lift[i] = startHeight;
            frameOf[i] = -1;
            tr[i].gameObject.SetActive(true);
            active[activeCount++] = i;
            TotalSpawned++;
            if (activeCount > PeakCount) PeakCount = activeCount;
            Place(i);
            return true;
        }

        public Vector2 PositionAt(int k) { return pos[active[k]]; }
        public bool IsDyingAt(int k) { return dying[active[k]] >= 0f; }

        /// <summary>Units that are alive and not already being knocked out.</summary>
        public int StandingCount
        {
            get
            {
                int n = 0;
                for (int k = 0; k < activeCount; k++) if (dying[active[k]] < 0f) n++;
                return n;
            }
        }

        public void Tick(float dt)
        {
            if (!ready || dt <= 0f) return;
            CrowdGame.GameState state = game.State;
            EnemyTower tower = game.tower;
            bool towerAlive = tower != null && !tower.Destroyed;
            Vector2 towerPos = tower != null ? tower.Position : Vector2.zero;
            int others = IsPlayer ? game.RefreshOtherTowers() : 0; // twin towers / several bases
            float attractZ = game.TowerApproachZ;
            float steer = 1f - Mathf.Exp(-acceleration * dt);

            // 1. Run.
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                Vector2 p = pos[i];
                Vector2 desired;
                if (IsPlayer)
                {
                    desired = new Vector2(0f, state == CrowdGame.GameState.Won ? speed * 0.6f : speed);
                    if ((towerAlive || others > 0) && p.y > attractZ)
                    {
                        Vector2 goal = towerPos;
                        float best = towerAlive ? (towerPos - p).sqrMagnitude : float.MaxValue;
                        for (int o = 0; o < others; o++)
                        {
                            EnemyTower ot = game.OtherTower(o);
                            if (ot.Destroyed) continue;
                            float d2 = (ot.Position - p).sqrMagnitude;
                            if (d2 < best) { best = d2; goal = ot.Position; }
                        }
                        Vector2 to = goal - p;
                        float d = to.magnitude;
                        if (d > 0.001f) desired = to / d * speed;
                    }
                }
                else
                {
                    desired = state == CrowdGame.GameState.Lost ? Vector2.zero : new Vector2(0f, -speed);
                }
                vel[i] += (desired - vel[i]) * steer;
                prev[i] = p;
                pos[i] = p + vel[i] * dt;
                age[i] += dt;
            }

            // 2. Push overlapping units apart.
            for (int it = 0; it < solverIterations; it++) Separate();

            // 3. Track edges, walls, barriers, tower and gates.
            float hw = game.trackHalfWidth - radius;
            float maxZ = game.trackEndZ - radius;
            Wall[] walls = game.walls;
            Gate[] gates = game.gates;
            PushBarrier[] barriers = game.barriers;
            Tunnel[] tunnels = game.tunnels;
            Crate[] crates = game.crates;
            Sweeper[] sweepers = game.sweepers;
            int nb = barriers != null ? barriers.Length : 0;
            int[] pushing = IsPlayer ? game.PushCountsBuffer(nb) : null;
            if (pushing != null) for (int b = 0; b < nb; b++) pushing[b] = 0;

            int count = activeCount; // units copied this frame are handled next frame
            for (int k = 0; k < count; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                Vector2 p = pos[i];

                if (p.x < -hw) { p.x = -hw; if (vel[i].x < 0f) vel[i].x = 0f; }
                else if (p.x > hw) { p.x = hw; if (vel[i].x > 0f) vel[i].x = 0f; }
                if (p.y > maxZ) p.y = maxZ;
                if (p.y < game.trackStartZ) p.y = game.trackStartZ;

                for (int w = 0; walls != null && w < walls.Length; w++)
                {
                    Wall wall = walls[w];
                    if (wall == null || !wall.isActiveAndEnabled) continue;
                    PushOutOfBox(ref p, prev[i], wall.MinX, wall.MaxX, wall.MinZ, wall.MaxZ, radius, wall.slideAroundEnds, i, wall.slideBias);
                }

                for (int s = 0; sweepers != null && s < sweepers.Length; s++)
                {
                    if (sweepers[s] != null) sweepers[s].Collide(ref p, prev[i], radius);
                }

                // Crates: a player unit that touches one is used up and counts it down.
                bool usedUp = false;
                bool fell = false;
                for (int c = 0; crates != null && c < crates.Length; c++)
                {
                    Crate crate = crates[c];
                    if (crate == null) continue;
                    if (crate.Solid && PushOutOfBox(ref p, prev[i], crate.MinX, crate.MaxX, crate.MinZ, crate.MaxZ, radius, false, i) && IsPlayer && !usedUp)
                    {
                        usedUp = true;
                        pos[i] = p;
                        KillUnit(i, (i & 3) == 0);
                        game.OnCrateHit(crate, new Vector3(p.x, 0.6f, p.y));
                    }
                    else if (!IsPlayer && crate.InPit(p))
                    {
                        fell = true;
                    }
                }
                if (usedUp) continue;
                if (fell)
                {
                    pos[i] = p;
                    dying[i] = 0f;
                    diveToTower[i] = true;
                    diveTarget[i] = p;
                    lift[i] = -1f;
                    Knockouts++;
                    continue;
                }

                for (int b = 0; b < nb; b++)
                {
                    PushBarrier bar = barriers[b];
                    if (bar == null) continue;
                    // Player units can follow the wall as it tips away; enemies behind it are held
                    // until it lands on them.
                    bool solid = IsPlayer ? !bar.IsOpen : !bar.Landed;
                    if (!solid) continue;
                    PushOutOfBox(ref p, prev[i], bar.MinX, bar.MaxX, bar.FrontZ, bar.BackZ, radius, false, i);
                    if (pushing != null && bar.InZone(p)) pushing[b]++;
                }

                if (IsPlayer)
                {
                    bool hitOther = false;
                    for (int o = 0; o < others && !hitOther; o++)
                    {
                        EnemyTower ot = game.OtherTower(o);
                        if (ot.Destroyed) continue;
                        Vector2 dt2 = p - ot.Position;
                        float reach2 = ot.radius + radius;
                        if (dt2.sqrMagnitude < reach2 * reach2)
                        {
                            pos[i] = p;
                            ot.Damage(damagePerUnit);
                            HitsOnTower++;
                            dying[i] = 0f;
                            diveToTower[i] = true;
                            diveTarget[i] = ot.Position;
                            game.OnTowerHit(new Vector3(p.x, 1f, p.y));
                            hitOther = true;
                        }
                    }
                    if (hitOther) continue;
                    if (towerAlive)
                    {
                        Vector2 d = p - towerPos;
                        float reach = tower.radius + radius;
                        if (d.sqrMagnitude < reach * reach)
                        {
                            pos[i] = p;
                            tower.Damage(damagePerUnit);
                            HitsOnTower++;
                            dying[i] = 0f;
                            diveToTower[i] = true;
                            diveTarget[i] = towerPos;
                            game.OnTowerHit(new Vector3(p.x, 1f, p.y));
                            towerAlive = !tower.Destroyed;
                            continue;
                        }
                    }

                    bool swallowed = false;
                    for (int t = 0; tunnels != null && t < tunnels.Length; t++)
                    {
                        Tunnel tunnel = tunnels[t];
                        if (tunnel == null || !tunnel.InMouth(p) || !tunnel.Enqueue(gateMask[i])) continue;
                        pos[i] = p;
                        Swallow(i, tunnel.MouthPoint);
                        swallowed = true;
                        break;
                    }
                    if (swallowed) continue;

                    bool skulled = false;
                    for (int g = 0; gates != null && g < gates.Length; g++)
                    {
                        Gate gate = gates[g];
                        if (gate == null) continue;
                        int bit = 1 << gate.index;
                        if ((gateMask[i] & bit) != 0 || !gate.Contains(p)) continue;
                        gateMask[i] |= bit;
                        gate.OnUnitPassed();
                        if (gate.Kills)
                        {
                            pos[i] = p;
                            KillUnit(i, true);
                            skulled = true;
                            break;
                        }
                        MakeCopies(i, p, gate.multiplier - 1);
                        game.OnGateCopy(gate, new Vector3(p.x, 0.6f, p.y));
                    }
                    if (skulled) continue;
                }
                else
                {
                    // Enemies multiply through the gates on their way down too (skull gates let them by).
                    for (int g = 0; game.gatesMultiplyEnemies && gates != null && g < gates.Length; g++)
                    {
                        Gate gate = gates[g];
                        if (gate == null || gate.Kills) continue;
                        int bit = 1 << gate.index;
                        if ((gateMask[i] & bit) != 0 || !gate.Contains(p)) continue;
                        gateMask[i] |= bit;
                        gate.OnUnitPassed();
                        MakeCopies(i, p, gate.multiplier - 1);
                        game.OnEnemyGateCopy(gate, new Vector3(p.x, 0.6f, p.y));
                    }
                    if (p.y <= game.BreachZ)
                    {
                        pos[i] = p;
                        KillUnit(i, true);
                        game.OnEnemyBreach();
                        continue;
                    }
                }

                pos[i] = p;
            }

            // CrowdGame reports the push counts to the barriers once champions have added theirs.

            // 4. Move the GameObjects; finish units that were knocked out.
            for (int k = activeCount - 1; k >= 0; k--)
            {
                int i = active[k];
                if (dying[i] >= 0f)
                {
                    dying[i] += dt;
                    if (dying[i] >= deathTime)
                    {
                        tr[i].gameObject.SetActive(false);
                        freeList[freeCount++] = i;
                        active[k] = active[--activeCount];
                        continue;
                    }
                    if (diveToTower[i]) pos[i] = Vector2.Lerp(pos[i], diveTarget[i], dt * 10f);
                }
                Place(i);
            }
        }

        /// <summary>
        /// Stage change: moves every unit by dz along the track and keeps the run cycle going, with no
        /// steering or collisions (the world is scrolling past).
        /// </summary>
        public void Drift(float dt, float dz)
        {
            if (!ready) return;
            for (int k = activeCount - 1; k >= 0; k--)
            {
                int i = active[k];
                age[i] += dt;
                if (dying[i] >= 0f)
                {
                    // Knocked-out units finish their poof while the stage rolls.
                    dying[i] += dt;
                    if (dying[i] >= deathTime)
                    {
                        tr[i].gameObject.SetActive(false);
                        freeList[freeCount++] = i;
                        active[k] = active[--activeCount];
                        continue;
                    }
                }
                pos[i].y += dz;
                prev[i] = pos[i];
                Place(i);
            }
        }

        /// <summary>A unit slides into a tunnel mouth and shrinks away (not a knockout).</summary>
        void Swallow(int i, Vector2 into)
        {
            if (dying[i] >= 0f) return;
            dying[i] = 0f;
            diveToTower[i] = true;
            diveTarget[i] = into;
        }

        /// <summary>Starts knocking out a unit by its pool index. puff: show the burst effect.</summary>
        void KillUnit(int i, bool puff)
        {
            if (dying[i] >= 0f) return;
            dying[i] = 0f;
            diveToTower[i] = false;
            Knockouts++;
            if (puff) game.OnUnitKnockedOut(new Vector3(pos[i].x, 0.45f, pos[i].y), fxColor);
        }

        /// <summary>
        /// Every unit of this crowd that touches a unit of <paramref name="other"/> is knocked out with
        /// it, one for one. Returns the number of pairs.
        /// </summary>
        public int Clash(Crowd other)
        {
            if (!ready || other == null || !other.ready || other.activeCount == 0) return 0;
            other.BuildGrid();
            float reach = radius + other.radius;
            int pairs = 0;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                int j = other.FindNear(pos[i], reach);
                if (j < 0) continue;
                Vector2 mid = (pos[i] + other.pos[j]) * 0.5f;
                KillUnit(i, false);
                other.KillUnit(j, false);
                game.OnClash(new Vector3(mid.x, 0.45f, mid.y), fxColor, other.fxColor);
                pairs++;
            }
            return pairs;
        }

        /// <summary>Knocks out every standing unit inside a box on the ground. Returns how many.</summary>
        public int KillInBox(float minX, float maxX, float minZ, float maxZ)
        {
            int n = 0;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                Vector2 p = pos[i];
                if (p.x < minX - radius || p.x > maxX + radius || p.y < minZ - radius || p.y > maxZ + radius) continue;
                KillUnit(i, n < 40);
                n++;
            }
            return n;
        }

        /// <summary>Knocks out every standing unit, with a puff for the first few.</summary>
        public void KillAll()
        {
            int n = 0;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                KillUnit(i, n < 60);
                n++;
            }
        }

        /// <summary>Knocks out up to <paramref name="max"/> standing units within r of c. Returns how many.</summary>
        public int KillInCircle(Vector2 c, float r, int max)
        {
            int n = 0;
            float r2 = r * r;
            for (int k = 0; k < activeCount && n < max; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f || (pos[i] - c).sqrMagnitude > r2) continue;
                KillUnit(i, true);
                n++;
            }
            return n;
        }

        /// <summary>Moves standing units out of a circle (used to let a champion barge through).</summary>
        public void PushOutOfCircle(Vector2 c, float r)
        {
            float reach = r + radius;
            float reach2 = reach * reach;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                Vector2 d = pos[i] - c;
                float d2 = d.sqrMagnitude;
                if (d2 >= reach2) continue;
                if (d2 < 0.0001f) d = new Vector2((i & 1) == 0 ? 0.01f : -0.01f, 0f);
                pos[i] = c + d.normalized * reach;
            }
        }

        void MakeCopies(int i, Vector2 p, int copies)
        {
            for (int c = 0; c < copies; c++)
            {
                // Alternate sides: +1, -1, +2, -2 ... gaps of cloneSpread.
                int step = c / 2 + 1;
                float side = ((c + i) % 2 == 0 ? 1f : -1f) * step * cloneSpread;
                Vector2 at = new Vector2(p.x + side, p.y + Random.Range(-0.05f, 0.05f));
                if (Spawn(at, vel[i], gateMask[i], 0.35f)) CopiesMade++;
            }
        }

        /// <summary>Sorts standing units into grid cells. Separate and Clash use it.</summary>
        public void BuildGrid()
        {
            for (int c = 0; c < cellHead.Length; c++) cellHead[c] = -1;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                cellNext[i] = -1;
                if (dying[i] >= 0f) continue;
                int idx = CellIndex(pos[i]);
                cellNext[i] = cellHead[idx];
                cellHead[idx] = i;
            }
        }

        /// <summary>A standing unit within dist of p (needs BuildGrid this frame), or -1.</summary>
        int FindNear(Vector2 p, float dist)
        {
            float d2max = dist * dist;
            int span = Mathf.CeilToInt(dist / cell);
            int cx = Mathf.Clamp((int)((p.x - gridMinX) / cell), 0, cols - 1);
            int cz = Mathf.Clamp((int)((p.y - gridMinZ) / cell), 0, rows - 1);
            for (int z = Mathf.Max(0, cz - span); z <= Mathf.Min(rows - 1, cz + span); z++)
            {
                for (int x = Mathf.Max(0, cx - span); x <= Mathf.Min(cols - 1, cx + span); x++)
                {
                    int j = cellHead[z * cols + x];
                    while (j != -1)
                    {
                        if (dying[j] < 0f && (pos[j] - p).sqrMagnitude < d2max) return j;
                        j = cellNext[j];
                    }
                }
            }
            return -1;
        }

        void Separate()
        {
            BuildGrid();
            float minDist = radius * 2f;
            float minDist2 = minDist * minDist;
            for (int k = 0; k < activeCount; k++)
            {
                int i = active[k];
                if (dying[i] >= 0f) continue;
                int cx = Mathf.Clamp((int)((pos[i].x - gridMinX) / cell), 0, cols - 1);
                int cz = Mathf.Clamp((int)((pos[i].y - gridMinZ) / cell), 0, rows - 1);
                for (int dz = -1; dz <= 1; dz++)
                {
                    int z = cz + dz;
                    if (z < 0 || z >= rows) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx;
                        if (x < 0 || x >= cols) continue;
                        int j = cellHead[z * cols + x];
                        while (j != -1)
                        {
                            if (j > i)
                            {
                                Vector2 delta = pos[j] - pos[i];
                                float d2 = delta.sqrMagnitude;
                                if (d2 < minDist2)
                                {
                                    if (d2 < 0.000001f)
                                    {
                                        delta = new Vector2(((i + j) & 1) == 0 ? 0.01f : -0.01f, 0.005f);
                                        d2 = delta.sqrMagnitude;
                                    }
                                    float d = Mathf.Sqrt(d2);
                                    Vector2 push = delta / d * ((minDist - d) * 0.5f * separation);
                                    pos[i] -= push;
                                    pos[j] += push;
                                }
                            }
                            j = cellNext[j];
                        }
                    }
                }
            }
        }

        int CellIndex(Vector2 p)
        {
            int cx = Mathf.Clamp((int)((p.x - gridMinX) / cell), 0, cols - 1);
            int cz = Mathf.Clamp((int)((p.y - gridMinZ) / cell), 0, rows - 1);
            return cz * cols + cx;
        }

        /// <summary>
        /// Moves a circle out of a box. A unit that runs head-on into the near end of a thin wall is
        /// nudged towards the closer side so it slides around instead of sticking.
        /// </summary>
        /// <summary>
        /// As PushOutOfBox, but a unit that started the frame clear of one side of the box and now
        /// overlaps it (or has crossed it, after a long frame or a hard shove from the crowd) goes back
        /// out of that same side, so nothing tunnels through thin walls.
        /// </summary>
        public static bool PushOutOfBox(ref Vector2 p, Vector2 from, float minX, float maxX, float minZ, float maxZ, float r, bool slide, int parity, int bias = 0)
        {
            float x0 = minX - r, x1 = maxX + r, z0 = minZ - r, z1 = maxZ + r;
            const float eps = 0.001f;
            // Faces only: round the corners with the normal closest-point push below.
            bool spanX = p.x > minX && p.x < maxX;
            bool spanZ = p.y > minZ && p.y < maxZ;
            bool hit = false;
            if (from.y <= z0 + eps && p.y > z0 && spanX) { p.y = z0; hit = true; }
            else if (from.y >= z1 - eps && p.y < z1 && spanX) { p.y = z1; hit = true; }
            else if (from.x <= x0 + eps && p.x > x0 && spanZ) { p.x = x0; hit = true; }
            else if (from.x >= x1 - eps && p.x < x1 && spanZ) { p.x = x1; hit = true; }
            if (!hit) return PushOutOfBox(ref p, minX, maxX, minZ, maxZ, r, slide, parity, bias);
            if (slide && (p.y < minZ || p.y > maxZ) && p.x >= minX - r * 0.5f && p.x <= maxX + r * 0.5f)
            {
                float mid = (minX + maxX) * 0.5f;
                float dir = bias != 0 ? Mathf.Sign(bias) : p.x > mid ? 1f : p.x < mid ? -1f : ((parity & 1) == 0 ? 1f : -1f);
                p.x += dir * r * 0.35f;
            }
            return true;
        }

        public static bool PushOutOfBox(ref Vector2 p, float minX, float maxX, float minZ, float maxZ, float r, bool slide, int parity, int bias = 0)
        {
            float cx = Mathf.Clamp(p.x, minX, maxX);
            float cz = Mathf.Clamp(p.y, minZ, maxZ);
            float dx = p.x - cx;
            float dz = p.y - cz;
            float d2 = dx * dx + dz * dz;
            if (d2 >= r * r) return false;

            if (d2 > 0.0000001f)
            {
                float d = Mathf.Sqrt(d2);
                p.x = cx + dx / d * r;
                p.y = cz + dz / d * r;
            }
            else
            {
                float left = p.x - minX, right = maxX - p.x, near = p.y - minZ, far = maxZ - p.y;
                float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(near, far));
                if (m == left) p.x = minX - r;
                else if (m == right) p.x = maxX + r;
                else if (m == near) p.y = minZ - r;
                else p.y = maxZ + r;
            }

            if (slide && (p.y < minZ || p.y > maxZ) && p.x >= minX - r * 0.5f && p.x <= maxX + r * 0.5f)
            {
                float mid = (minX + maxX) * 0.5f;
                float dir = bias != 0 ? Mathf.Sign(bias) : p.x > mid ? 1f : p.x < mid ? -1f : ((parity & 1) == 0 ? 1f : -1f);
                p.x += dir * r * 0.35f;
            }
            return true;
        }

        void Place(int i)
        {
            Transform t = tr[i];
            Vector2 p = pos[i];
            float ground = game.GroundHeight(p);
            // New units pop in from their start size with a little overshoot (gate copies, shots).
            float scale = 1f;
            if (pop[i] < 1f && age[i] < popTime)
            {
                float k = age[i] / popTime;
                const float c1 = 2.2f, c3 = c1 + 1f;
                float back = 1f + c3 * (k - 1f) * (k - 1f) * (k - 1f) + c1 * (k - 1f) * (k - 1f);
                scale = Mathf.LerpUnclamped(pop[i], 1f, back);
            }
            float cycle = age[i] * bobSpeed + phase[i];
            bool down = dying[i] >= 0f;
            if (down) scale *= Mathf.Max(0f, 1f - dying[i] / deathTime) * (1f + dying[i] * 3f);
            float bob = down ? 0f : Mathf.Abs(Mathf.Sin(cycle)) * bobHeight;
            const float hopTime = 0.5f;
            if (lift[i] > 0f && age[i] < hopTime)
            {
                float h = age[i] / hopTime;
                bob += lift[i] * (1f - h) + 3.2f * h * (1f - h);
            }
            if (down && lift[i] < 0f) bob -= dying[i] / deathTime * 1.2f; // falling into a pit
            t.localPosition = new Vector3(p.x, ground + bob, p.y);
            Vector2 v = vel[i];
            if (v.sqrMagnitude > 0.04f) t.localRotation = Quaternion.LookRotation(new Vector3(v.x, 0f, v.y)) * Quaternion.Euler(lean, 0f, 0f);
            float squash = down ? 1f : 1f + Mathf.Cos(cycle * 2f) * 0.05f;
            t.localScale = new Vector3(scale / Mathf.Sqrt(squash), scale * squash, scale / Mathf.Sqrt(squash));

            if (runFrames != null && runFrames.Length > 0 && mf[i] != null && !down)
            {
                int n = runFrames.Length;
                int f = (int)(cycle / 6.2831853f * n) % n;
                if (f < 0) f += n;
                if (f != frameOf[i])
                {
                    frameOf[i] = f;
                    mf[i].sharedMesh = runFrames[f];
                }
            }
        }
    }
}
