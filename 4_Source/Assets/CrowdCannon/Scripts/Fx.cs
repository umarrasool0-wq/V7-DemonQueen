using UnityEngine;

namespace CrowdCannon
{
    public enum Sound { Shoot, EnemyShoot, Gate, Clash, TowerHit, WallBreak, WallLand, Boom, Win, Lose, Wave, Click, Charged, ChampionLaunch, ChampionStomp, Upgrade, BossRoar, BossLand, Whoosh, Pop, CrateBreak }

    /// <summary>How one kind of particle moves and looks (puffs, sparks, dust, confetti).</summary>
    [System.Serializable]
    public class BitStyle
    {
        public float lifeMin = 0.3f, lifeMax = 0.5f;
        public float speedMin = 1.5f, speedMax = 3.5f;
        [Tooltip("Size in world units.")]
        public float sizeMin = 0.25f, sizeMax = 0.5f;
        [Tooltip("Times normal gravity; below 0 drifts up.")]
        public float gravity = 0f;
        [Tooltip("Particles start anywhere in this radius around the burst point.")]
        public float radius = 0.15f;
        [Tooltip("Above 0: faster particles slow down towards this speed (confetti floating down).")]
        public float speedLimit = 0f;
        [Tooltip("Degrees per second, either way.")]
        public float spin = 0f;
        public bool shrink, grow;
        [Tooltip("Fire upwards in a cone instead of out in every direction.")]
        public bool upward;
        [Tooltip("Most of these on screen; the oldest is reused after that.")]
        public int max = 200;
        public bool square;
    }

    /// <summary>
    /// One place for effects and sounds. Particles are pooled sprites that this script moves, fades and
    /// turns to face the camera itself (no Unity particle systems, which Luna only partly supports), so
    /// hundreds of bursts cost little. Sounds play through a small pool of AudioSources, with a short
    /// cooldown per sound so a big crowd doesn't turn into noise.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        [Header("Particles (set up by the scene builder)")]
        [Tooltip("Soft round sprite for puffs, sparks and dust.")]
        public Sprite softSprite;
        [Tooltip("Square sprite for confetti.")]
        public Sprite squareSprite;
        [Tooltip("The camera particles turn to face (the game's camera).")]
        public Camera view;
        public BitStyle puffStyle = new BitStyle();
        public BitStyle sparkStyle = new BitStyle();
        public BitStyle dustStyle = new BitStyle();
        public BitStyle confettiStyle = new BitStyle();
        [Tooltip("Colours confetti pieces are picked from.")]
        public Color[] confettiColors =
        {
            new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.85f, 1f), new Color(1f, 0.35f, 0.55f),
            new Color(0.4f, 1f, 0.45f), new Color(0.75f, 0.45f, 1f), Color.white,
        };
        [Tooltip("Most particles started per frame across all bursts.")]
        public int particleBudget = 90;
        [Header("Shockwave rings")]
        [Tooltip("Ring sprite laid flat on the ground and grown outwards.")]
        public Sprite ringSprite;
        [Tooltip("Shockwave rings that can show at once.")]
        public int ringPool = 8;

        [Header("Sounds")]
        public AudioClip shoot;
        public AudioClip gate;
        public AudioClip clash;
        public AudioClip towerHit;
        public AudioClip wallBreak;
        public AudioClip wallLand;
        public AudioClip boom;
        public AudioClip win;
        public AudioClip lose;
        public AudioClip wave;
        public AudioClip click;
        public AudioClip upgrade;
        public AudioClip bossRoar;
        public AudioClip whoosh;
        public AudioClip pop;
        public AudioClip crateBreak;
        [Tooltip("Master volume of all sounds (0 to 1).")]
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Turn every sound off.")]
        public bool muted;
        [Tooltip("Sounds that can play at once. More = fuller, but heavier on low-end phones.")]
        public int voices = 12;

        AudioSource[] sources;
        int nextSource;
        readonly float[] lastPlayed = new float[24];
        float clock;
        int budget;

        SpriteRenderer[] rings;
        float[] ringT;
        float[] ringLife;
        float[] ringSize;
        Color[] ringColor;
        int nextRing;

        public void Init()
        {
            budget = particleBudget;
            InitRings();
            InitBits();
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -10f;
            if (sources != null || !Application.isPlaying) return;
            sources = new AudioSource[Mathf.Max(1, voices)];
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                sources[i] = s;
            }
        }

        public void Tick(float dt)
        {
            clock += dt;
            budget = particleBudget;
            TickRings(dt);
            TickBits(dt);
        }

        void InitRings()
        {
            if (rings != null || ringSprite == null || ringPool <= 0) return;
            rings = new SpriteRenderer[ringPool];
            ringT = new float[ringPool];
            ringLife = new float[ringPool];
            ringSize = new float[ringPool];
            ringColor = new Color[ringPool];
            for (int i = 0; i < ringPool; i++)
            {
                GameObject go = new GameObject("Ring " + i);
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ringSprite;
                sr.sortingOrder = 5;
                go.SetActive(false);
                rings[i] = sr;
                ringT[i] = -1f;
            }
        }

        /// <summary>A ring that races out along the ground from <paramref name="at"/> and fades (impacts, landings).</summary>
        public void Ring(Vector3 at, Color color, float size, float life = 0.5f)
        {
            InitRings();
            if (rings == null) return;
            int i = nextRing;
            nextRing = (nextRing + 1) % rings.Length;
            ringT[i] = 0f;
            ringLife[i] = Mathf.Max(0.05f, life);
            ringSize[i] = size;
            ringColor[i] = color;
            rings[i].transform.position = new Vector3(at.x, Mathf.Max(0.05f, at.y), at.z);
            rings[i].gameObject.SetActive(true);
            ApplyRing(i);
        }

        void TickRings(float dt)
        {
            if (rings == null) return;
            for (int i = 0; i < rings.Length; i++)
            {
                if (ringT[i] < 0f) continue;
                ringT[i] += dt;
                if (ringT[i] >= ringLife[i])
                {
                    ringT[i] = -1f;
                    rings[i].gameObject.SetActive(false);
                    continue;
                }
                ApplyRing(i);
            }
        }

        void ApplyRing(int i)
        {
            float k = ringT[i] / ringLife[i];
            float grow = 1f - (1f - k) * (1f - k) * (1f - k);
            rings[i].transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, grow) * ringSize[i];
            Color c = ringColor[i];
            c.a *= 1f - k * k;
            rings[i].color = c;
        }

        // ------------------------------------------------------------ particles

        BitPool puffs, sparks, dust, confetti;

        void InitBits()
        {
            if (puffs != null) return;
            puffs = new BitPool(transform, "Puffs", softSprite, puffStyle);
            sparks = new BitPool(transform, "Sparks", softSprite, sparkStyle);
            dust = new BitPool(transform, "Dust", softSprite, dustStyle);
            confetti = new BitPool(transform, "Confetti", squareSprite != null ? squareSprite : softSprite, confettiStyle);
        }

        void TickBits(float dt)
        {
            if (puffs == null) return;
            Camera c = view != null ? view : Camera.main;
            Quaternion face = c != null ? c.transform.rotation : Quaternion.identity;
            puffs.Tick(dt, face);
            sparks.Tick(dt, face);
            dust.Tick(dt, face);
            confetti.Tick(dt, face);
        }

        /// <summary>Removes every particle on screen (used when a level restarts).</summary>
        public void ClearAll()
        {
            if (puffs != null)
            {
                puffs.Clear();
                sparks.Clear();
                dust.Clear();
                confetti.Clear();
            }
            if (rings != null)
                for (int i = 0; i < rings.Length; i++)
                {
                    ringT[i] = -1f;
                    rings[i].gameObject.SetActive(false);
                }
        }

        public void Puff(Vector3 at, Color color, int count)
        {
            Emit(puffs, at, color, count);
        }

        public void Sparks(Vector3 at, Color color, int count)
        {
            Emit(sparks, at, color, count);
        }

        public void Dust(Vector3 at, int count)
        {
            Emit(dust, at, new Color(0.92f, 0.9f, 0.86f, 0.9f), count);
        }

        /// <summary>A line of dust puffs between two points, e.g. along a fallen wall.</summary>
        public void DustLine(Vector3 from, Vector3 to, int puffsPerUnit)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) * puffsPerUnit));
            for (int i = 0; i <= n; i++) Dust(Vector3.Lerp(from, to, (float)i / n), 2);
        }

        public void Confetti(Vector3 at, int count)
        {
            InitBits();
            for (int i = 0; i < count; i++)
            {
                Color c = confettiColors.Length > 0 ? confettiColors[Random.Range(0, confettiColors.Length)] : Color.white;
                confetti.Emit(at, c, 1);
            }
        }

        void Emit(BitPool pool, Vector3 at, Color color, int count)
        {
            InitBits();
            if (pool == null || count <= 0 || budget <= 0) return;
            count = Mathf.Min(count, budget);
            budget -= count;
            pool.Emit(at, color, count);
        }

        /// <summary>
        /// A pool of sprites for one kind of particle. Sprites are made as they are first needed, up to
        /// the style's max; after that the oldest is reused.
        /// </summary>
        class BitPool
        {
            readonly BitStyle style;
            readonly Transform root;
            readonly Sprite sprite;
            readonly float spriteSize;
            readonly SpriteRenderer[] r;
            readonly Vector3[] pos, vel;
            readonly float[] age, life, size, rot, spin;
            readonly Color[] col;
            int made, next;

            public BitPool(Transform parent, string name, Sprite sprite, BitStyle style)
            {
                this.style = style;
                this.sprite = sprite;
                root = new GameObject(name).transform;
                root.SetParent(parent, false);
                spriteSize = sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;
                int max = Mathf.Max(1, style.max);
                r = new SpriteRenderer[max];
                pos = new Vector3[max];
                vel = new Vector3[max];
                age = new float[max];
                life = new float[max];
                size = new float[max];
                rot = new float[max];
                spin = new float[max];
                col = new Color[max];
            }

            public void Emit(Vector3 at, Color color, int count)
            {
                if (sprite == null) return;
                for (int n = 0; n < count; n++)
                {
                    int i = next;
                    next = (next + 1) % r.Length;
                    if (r[i] == null)
                    {
                        GameObject go = new GameObject("Bit");
                        go.transform.SetParent(root, false);
                        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = sprite;
                        sr.sortingOrder = 6;
                        r[i] = sr;
                        made++;
                    }
                    Vector3 dir;
                    if (style.upward)
                    {
                        Vector2 d = Random.insideUnitCircle * 0.53f; // a cone of about 28 degrees
                        dir = new Vector3(d.x, 1f, d.y).normalized;
                        Vector2 o = Random.insideUnitCircle * style.radius;
                        pos[i] = at + new Vector3(o.x, 0f, o.y);
                    }
                    else
                    {
                        dir = Random.onUnitSphere;
                        pos[i] = at + dir * Random.Range(0f, style.radius);
                    }
                    vel[i] = dir * Random.Range(style.speedMin, style.speedMax);
                    age[i] = 0f;
                    life[i] = Mathf.Max(0.05f, Random.Range(style.lifeMin, style.lifeMax));
                    size[i] = Random.Range(style.sizeMin, style.sizeMax);
                    rot[i] = Random.Range(0f, 360f);
                    spin[i] = Random.Range(-style.spin, style.spin);
                    col[i] = color;
                    r[i].gameObject.SetActive(true);
                }
            }

            public void Tick(float dt, Quaternion face)
            {
                float gravity = -9.81f * style.gravity * dt;
                float damp = style.speedLimit > 0f ? Mathf.Pow(0.92f, dt * 60f) : 1f;
                for (int i = 0; i < made; i++)
                {
                    SpriteRenderer sr = r[i];
                    if (sr == null || !sr.gameObject.activeSelf) continue;
                    age[i] += dt;
                    float k = age[i] / life[i];
                    if (k >= 1f)
                    {
                        sr.gameObject.SetActive(false);
                        continue;
                    }
                    Vector3 v = vel[i];
                    v.y += gravity;
                    if (style.speedLimit > 0f)
                    {
                        float sp = v.magnitude;
                        if (sp > style.speedLimit) v *= (style.speedLimit + (sp - style.speedLimit) * damp) / sp;
                    }
                    vel[i] = v;
                    pos[i] += v * dt;
                    rot[i] += spin[i] * dt;

                    float scale = size[i];
                    if (style.shrink) scale *= 1f - k * k * (3f - 2f * k);
                    else if (style.grow) scale *= Mathf.Lerp(0.6f, 1.3f, k);
                    Color c = col[i];
                    if (k > 0.6f) c.a *= 1f - (k - 0.6f) / 0.4f;

                    Transform t = sr.transform;
                    t.position = pos[i];
                    t.rotation = face * Quaternion.Euler(0f, 0f, rot[i]);
                    float s = scale / spriteSize;
                    t.localScale = new Vector3(s, s, s);
                    sr.color = c;
                }
            }

            public void Clear()
            {
                for (int i = 0; i < made; i++) if (r[i] != null) r[i].gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ sounds

        [Tooltip("Stay silent until the player's first touch, as ad networks require.")]
        public bool waitForFirstTap = true;
        public bool SoundUnlocked { get; private set; }

        /// <summary>Called on every touch; the first one lets sounds play.</summary>
        public void Unlock() { SoundUnlocked = true; }

        public void Play(Sound sound, float pitch = 1f, float vol = 1f)
        {
            if (muted || (sources == null && Played == null) || (waitForFirstTap && !SoundUnlocked)) return;
            AudioClip clip = Clip(sound);
            if (clip == null) return;
            int id = (int)sound;
            if (clock - lastPlayed[id] < Cooldown(sound)) return;
            lastPlayed[id] = clock;
            float p = pitch * Random.Range(0.95f, 1.05f);
            if (sources != null)
            {
                AudioSource s = sources[nextSource];
                nextSource = (nextSource + 1) % sources.Length;
                s.pitch = p;
                s.PlayOneShot(clip, volume * vol);
            }
            if (Played != null) Played(clip, p, volume * vol);
        }

        /// <summary>Every sound that actually plays (clip, pitch, volume). Only the Editor's video recorder listens.</summary>
        public static System.Action<AudioClip, float, float> Played;

        AudioClip Clip(Sound s)
        {
            switch (s)
            {
                case Sound.Shoot: return shoot;
                case Sound.EnemyShoot: return shoot;
                case Sound.Charged: return gate;
                case Sound.ChampionLaunch: return wallLand;
                case Sound.ChampionStomp: return towerHit;
                case Sound.Gate: return gate;
                case Sound.Clash: return clash;
                case Sound.TowerHit: return towerHit;
                case Sound.WallBreak: return wallBreak;
                case Sound.WallLand: return wallLand;
                case Sound.Boom: return boom;
                case Sound.Win: return win;
                case Sound.Lose: return lose;
                case Sound.Wave: return wave;
                case Sound.Upgrade: return upgrade != null ? upgrade : gate;
                case Sound.BossRoar: return bossRoar != null ? bossRoar : boom;
                case Sound.BossLand: return boom;
                case Sound.Whoosh: return whoosh != null ? whoosh : wave;
                case Sound.Pop: return pop != null ? pop : gate;
                case Sound.CrateBreak: return crateBreak != null ? crateBreak : wallBreak;
                default: return click;
            }
        }

        static float Cooldown(Sound s)
        {
            switch (s)
            {
                case Sound.Shoot: return 0.05f;
                case Sound.EnemyShoot: return 0.12f;
                case Sound.ChampionStomp: return 0.08f;
                case Sound.Gate: return 0.06f;
                case Sound.Clash: return 0.045f;
                case Sound.TowerHit: return 0.07f;
                case Sound.Pop: return 0.05f;
                default: return 0f;
            }
        }
    }
}
