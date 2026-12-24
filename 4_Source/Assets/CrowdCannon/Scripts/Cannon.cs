using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// The player's cannon. It slides left and right along a rail, following the finger's horizontal
    /// drag, and fires a steady stream of units while the finger is down.
    /// </summary>
    public class Cannon : MonoBehaviour
    {
        [Tooltip("How far the cannon can slide either side of the track's centre.")]
        public float railHalfWidth = 3.4f;
        [Tooltip("Units fired per second while holding.")]
        public float fireRate = 8f;
        [Tooltip("Speed units leave the barrel at; they settle to the crowd's run speed.")]
        public float muzzleSpeed = 11f;
        [Tooltip("Sideways scatter of each shot, in world units per second.")]
        public float spread = 0.25f;
        [Tooltip("How quickly the cannon catches up with the finger.")]
        public float followSharpness = 22f;

        [Header("Visual (set up by the scene builder)")]
        public Transform barrel;
        public Transform muzzle;
        public Transform flash;
        public Transform body;
        public Transform[] wheels;
        [Header("Champion charge")]
        [Tooltip("Shots that fill the meter. Releasing with a full meter fires a Champion. 0 turns it off.")]
        public int shotsToCharge = 26;
        public RectTransform meterFill;
        public Image meterFillImage;
        public RectTransform meterRoot;
        [Tooltip("Champion meter colour while it fills.")]
        public Color meterColor = new Color(0.3f, 0.65f, 1f);
        [Tooltip("Champion meter colour when it is full (release to launch).")]
        public Color meterFullColor = new Color(1f, 0.82f, 0.15f);
        [Tooltip("Renderers that turn gold while charged.")]
        public Renderer[] chargeTint;
        public Material chargedMaterial;
        [Header("Upgrades (the item on the \"10\" crate)")]
        [Tooltip("One visual per tier; only the current tier's is shown. Tier 0 is the starting cannon.")]
        public GameObject[] tierVisuals;
        public Transform[] tierBodies;
        public Transform[] tierBarrels;
        public Transform[] tierMuzzles;
        [Tooltip("Units fired side by side per shot, per tier.")]
        public int[] tierUnitsPerShot = { 1, 2 };
        [Tooltip("Shots per second, per tier.")]
        public float[] tierFireRate = { 7f, 7f };
        [Tooltip("Sideways gap between the units of one shot (twin barrels).")]
        public float twinGap = 0.36f;
        [Tooltip("V6: extra cannons shown beside the main one as +1 crates arrive (hidden at start). Each fires like the main cannon.")]
        public Transform[] extraCannons;
        [Tooltip("Sideways gap between neighbouring cannons.")]
        public float extraGap = 0.95f;
        [Tooltip("Shots are kept on the track: |x| at most this.")]
        public float shotHalfWidth = 3.6f;
        public int ExtraCount { get; private set; }
        [Tooltip("V6: fire-rate multiplier (more +1 crates once every extra cannon is out).")]
        public float rateBonus = 1f;
        public bool CanAddCannon { get { return extraCannons != null && ExtraCount < extraCannons.Length; } }
        [Tooltip("Green ring on the ground and arrows that rise when the cannon upgrades.")]
        public SpriteRenderer upgradeRing;
        public SpriteRenderer[] upgradeArrows;
        [Tooltip("Materials that turn gold while charged (any slot of the tint renderers that uses one).")]
        public Material[] tintMaterials;

        [Tooltip("Colour of the little smoke puff at the muzzle.")]
        public Color smokeColor = new Color(1f, 1f, 1f, 0.8f);

        public bool Holding { get; private set; }
        public float TargetX { get { return targetX; } }
        public int ShotsFired { get; private set; }
        public float X { get { return transform.position.x; } }
        public float MuzzleZ { get { return muzzle != null ? muzzle.position.z : transform.position.z + 1f; } }

        float targetX;
        float fireTimer;
        float recoil;
        Vector3 barrelHome;
        Vector3 bodyHome;
        bool cached;
        float dustTimer;
        Fx fx;
        int charge;
        float chargedPulse;
        Material[] tintHome;
        Vector3 meterHome = Vector3.one;
        bool meterCached;
        Material[][] tintHomes;
        float upgradeT = -1f;
        Vector3[] arrowHome;

        public int Tier { get; private set; }
        public int MaxTier { get { return tierVisuals != null && tierVisuals.Length > 0 ? tierVisuals.Length - 1 : 0; } }
        public int UnitsPerShot { get { return tierUnitsPerShot != null && Tier < tierUnitsPerShot.Length ? Mathf.Max(1, tierUnitsPerShot[Tier]) : 1; } }
        public bool Upgrading { get { return upgradeT >= 0f; } }

        public bool ChargeEnabled { get { return shotsToCharge > 0; } }
        public bool Charged { get { return ChargeEnabled && charge >= shotsToCharge; } }
        public float Charge01 { get { return ChargeEnabled ? Mathf.Clamp01((float)charge / shotsToCharge) : 0f; } }

        void Cache()
        {
            if (cached) return;
            cached = true;
            if (barrel != null) barrelHome = barrel.localPosition;
            if (body != null) bodyHome = body.localScale;
            CacheMeter();
            if (chargeTint != null)
            {
                tintHome = new Material[chargeTint.Length];
                tintHomes = new Material[chargeTint.Length][];
                for (int i = 0; i < chargeTint.Length; i++)
                {
                    tintHome[i] = chargeTint[i] != null ? chargeTint[i].sharedMaterial : null;
                    tintHomes[i] = chargeTint[i] != null ? chargeTint[i].sharedMaterials : null;
                }
            }
            if (upgradeArrows != null)
            {
                arrowHome = new Vector3[upgradeArrows.Length];
                for (int i = 0; i < upgradeArrows.Length; i++) if (upgradeArrows[i] != null) arrowHome[i] = upgradeArrows[i].transform.localPosition;
            }
        }

        /// <summary>Back to the start of a round. <paramref name="keepCharge"/> carries the Champion charge (and
        /// the gold colour that goes with it) over from the round just won, so the cannon doesn't change colour as
        /// the next round rolls in.</summary>
        public void ResetCannon(bool keepCharge = false)
        {
            Cache();
            Holding = false;
            ShotsFired = 0;
            fireTimer = 0f;
            recoil = 0f;
            targetX = 0f;
            if (!keepCharge) charge = 0;
            ApplyCharge();
            Vector3 p = transform.position;
            p.x = 0f;
            transform.position = p;
            if (flash != null) flash.localScale = Vector3.zero;
            ApplyRecoil();
            upgradeT = -1f;
            ShowUpgradeFx(-1f);
            ExtraCount = 0;
            rateBonus = 1f;
            if (extraCannons != null) foreach (Transform e in extraCannons) if (e != null) e.gameObject.SetActive(false);
        }

        /// <summary>Shows tier <paramref name="tier"/>'s model and uses its barrel, muzzle and fire rate.</summary>
        public void SetTier(int tier)
        {
            Cache();
            recoil = 0f;
            ApplyRecoil();
            Tier = Mathf.Clamp(tier, 0, MaxTier);
            if (tierVisuals != null)
                for (int i = 0; i < tierVisuals.Length; i++) if (tierVisuals[i] != null) tierVisuals[i].SetActive(i == Tier);
            if (tierBodies != null && Tier < tierBodies.Length && tierBodies[Tier] != null) { body = tierBodies[Tier]; bodyHome = body.localScale; }
            if (tierBarrels != null && Tier < tierBarrels.Length && tierBarrels[Tier] != null) { barrel = tierBarrels[Tier]; barrelHome = barrel.localPosition; }
            if (tierMuzzles != null && Tier < tierMuzzles.Length && tierMuzzles[Tier] != null) muzzle = tierMuzzles[Tier];
            if (tierFireRate != null && Tier < tierFireRate.Length) fireRate = tierFireRate[Tier];
        }

        /// <summary>Moves up one tier with the green ring and rising arrows. Returns false at the top tier.</summary>
        public bool Upgrade()
        {
            if (Tier >= MaxTier) return false;
            SetTier(Tier + 1);
            upgradeT = 0f;
            recoil = 1f;
            return true;
        }

        void ShowUpgradeFx(float t)
        {
            bool on = t >= 0f && t < 1.2f;
            if (upgradeRing != null)
            {
                upgradeRing.gameObject.SetActive(on);
                if (on)
                {
                    float k = t / 1.2f;
                    upgradeRing.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 3.4f, Mathf.Sqrt(k));
                    upgradeRing.transform.localRotation = Quaternion.Euler(90f, t * 240f, 0f);
                    Color c = upgradeRing.color; c.a = k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f; upgradeRing.color = c;
                }
            }
            if (upgradeArrows == null || arrowHome == null) return;
            for (int i = 0; i < upgradeArrows.Length; i++)
            {
                SpriteRenderer a = upgradeArrows[i];
                if (a == null) continue;
                float local = t - i * 0.07f;
                bool show = on && local >= 0f && local < 0.8f;
                a.gameObject.SetActive(show);
                if (!show) continue;
                float k = local / 0.8f;
                a.transform.localPosition = arrowHome[i] + Vector3.up * (k * 2.2f);
                Color c = a.color; c.a = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f; a.color = c;
            }
        }

        public void SetHolding(bool hold)
        {
            // Fire the first shot the moment the finger goes down.
            if (hold && !Holding) fireTimer = 1f / Mathf.Max(0.01f, fireRate);
            Holding = hold;
        }

        public void SetTargetX(float x)
        {
            targetX = Mathf.Clamp(x, -railHalfWidth, railHalfWidth);
        }

        public void Tick(float dt, Crowd crowd, Fx effects)
        {
            Cache();
            fx = effects;
            Vector3 p = transform.position;
            float oldX = p.x;
            p.x = Mathf.Lerp(p.x, targetX, 1f - Mathf.Exp(-followSharpness * dt));
            transform.position = p;
            if (wheels != null)
            {
                float spin = (p.x - oldX) / 0.25f * Mathf.Rad2Deg;
                for (int i = 0; i < wheels.Length; i++) wheels[i].Rotate(0f, spin, 0f, Space.Self);
            }
            // Kick up dust when sliding fast.
            dustTimer -= dt;
            if (fx != null && dt > 0f && Mathf.Abs(p.x - oldX) / dt > 4f && dustTimer <= 0f)
            {
                dustTimer = 0.07f;
                fx.Dust(new Vector3(p.x - Mathf.Sign(p.x - oldX) * 0.5f, 0.15f, p.z - 0.3f), 1);
            }

            if (Holding && crowd != null)
            {
                float interval = 1f / Mathf.Max(0.01f, fireRate * rateBonus);
                fireTimer += dt;
                while (fireTimer >= interval)
                {
                    fireTimer -= interval;
                    Fire(crowd);
                }
            }

            recoil = Mathf.Max(0f, recoil - dt * 9f);
            ApplyRecoil();
            if (upgradeT >= 0f)
            {
                upgradeT += dt;
                ShowUpgradeFx(upgradeT);
                if (upgradeT >= 1.2f) upgradeT = -1f;
            }
            if (Charged)
            {
                chargedPulse += dt;
                CacheMeter();
                if (meterRoot != null) meterRoot.localScale = meterHome * (1f + Mathf.Abs(Mathf.Sin(chargedPulse * 8f)) * 0.12f);
            }
        }

        /// <summary>Sideways offset of extra cannon i: right, left, further right, further left...</summary>
        public float ExtraOffset(int i) { int k = i / 2 + 1; return (i % 2 == 0 ? 1f : -1f) * k * extraGap; }

        /// <summary>V6: shows the next extra cannon. False when all are out.</summary>
        public bool AddCannon()
        {
            if (!CanAddCannon) return false;
            Transform e = extraCannons[ExtraCount];
            if (e != null)
            {
                e.localPosition = new Vector3(ExtraOffset(ExtraCount), 0f, 0f);
                e.gameObject.SetActive(true);
            }
            ExtraCount++;
            upgradeT = 0f;
            return true;
        }

        void Fire(Crowd crowd)
        {
            int n = UnitsPerShot;
            bool any = false;
            for (int c = 0; c <= ExtraCount; c++)
            {
                float baseX = transform.position.x + (c == 0 ? 0f : ExtraOffset(c - 1));
                for (int s = 0; s < n; s++)
                {
                    float off = n > 1 ? (s - (n - 1) * 0.5f) * twinGap : 0f;
                    Vector2 at = new Vector2(Mathf.Clamp(baseX + off, -shotHalfWidth, shotHalfWidth), MuzzleZ);
                    Vector2 vel = new Vector2(Random.Range(-spread, spread), muzzleSpeed);
                    if (crowd.Spawn(at, vel, 0, 0.7f)) any = true;
                }
            }
            if (any)
            {
                ShotsFired++;
                recoil = 1f;
                if (ChargeEnabled && charge < shotsToCharge)
                {
                    charge++;
                    ApplyCharge();
                    if (Charged && fx != null)
                    {
                        fx.Play(Sound.Charged, 1.5f, 0.9f);
                        fx.Sparks(transform.position + Vector3.up * 1f, meterFullColor, 16);
                    }
                }
                if (fx != null)
                {
                    fx.Play(Sound.Shoot, 1f, 0.5f);
                    if (muzzle != null) fx.Puff(muzzle.position, smokeColor, 1);
                }
            }
        }

        /// <summary>Empties a full meter. Returns true if it was full (fire a Champion).</summary>
        public bool ConsumeCharge()
        {
            if (!Charged) return false;
            charge = 0;
            recoil = 1f;
            ApplyCharge();
            return true;
        }

        /// <summary>Remembers the meter's built scale once, so the charged pulse scales around it.</summary>
        void CacheMeter()
        {
            if (meterCached || meterRoot == null) return;
            meterHome = meterRoot.localScale;
            meterCached = true;
        }

        void ApplyCharge()
        {
            float k = Charge01;
            if (meterFill != null) meterFill.anchorMax = new Vector2(1f, k);
            if (meterFillImage != null) meterFillImage.color = Charged ? meterFullColor : meterColor;
            if (meterRoot != null)
            {
                meterRoot.gameObject.SetActive(ChargeEnabled);
                CacheMeter();
                if (!Charged) meterRoot.localScale = meterHome;
            }
            chargedPulse = 0f;
            if (chargeTint != null && tintHomes != null)
            {
                bool gold = Charged && chargedMaterial != null;
                for (int i = 0; i < chargeTint.Length; i++)
                {
                    if (chargeTint[i] == null || tintHomes[i] == null) continue;
                    Material[] home = tintHomes[i];
                    if (tintMaterials == null || tintMaterials.Length == 0)
                    {
                        chargeTint[i].sharedMaterial = gold ? chargedMaterial : tintHome[i];
                        continue;
                    }
                    Material[] now = new Material[home.Length];
                    for (int m = 0; m < home.Length; m++) now[m] = gold && System.Array.IndexOf(tintMaterials, home[m]) >= 0 ? chargedMaterial : home[m];
                    chargeTint[i].sharedMaterials = now;
                }
            }
        }

        void ApplyRecoil()
        {
            if (barrel != null) barrel.localPosition = barrelHome + new Vector3(0f, 0f, -0.22f * recoil);
            if (body != null) body.localScale = new Vector3(bodyHome.x * (1f + 0.06f * recoil), bodyHome.y * (1f - 0.08f * recoil), bodyHome.z);
            if (flash != null) flash.localScale = Vector3.one * (recoil > 0.55f ? 0.55f * recoil : 0f);
        }
    }
}
