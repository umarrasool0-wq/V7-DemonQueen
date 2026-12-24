using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// V3 "Kraken Island": the boss's name and HP bar at the top of the screen, as in the reference video
    /// ("Krill McKraken LVL 1", a red bar with a yellow trail and the HP number). Reads the current round's
    /// boss from <see cref="CrowdGame"/>; hidden on rounds without a boss and behind the end card.
    /// </summary>
    public class BossBar : MonoBehaviour
    {
        public CrowdGame game;
        [Tooltip("The bar and its labels; shown only while a boss is fighting.")]
        public GameObject root;
        public RectTransform fill;
        [Tooltip("The yellow trail that follows the red fill down after each hit.")]
        public RectTransform trail;
        public Text hpText;
        public Text levelText;
        [Tooltip("Seconds the trail waits before it catches up with the fill.")]
        public float trailDelay = 0.35f;
        [Tooltip("How fast the trail catches up (share of the bar per second).")]
        public float trailSpeed = 0.6f;
        [Tooltip("Every round's boss. Only the current round's shows, so a later round's squid never peeks over this one.")]
        public EnemyTower[] bosses;

        float shownK = 1f;
        float trailK = 1f;
        float trailWait;
        float punch;
        EnemyTower last;
        int lastHp = -1;
        Vector3 home = Vector3.one;
        bool cached;

        void LateUpdate() { Refresh(Time.deltaTime); }

        /// <summary>Updates the bar from the current boss. Called every frame; Editor tools call it directly.</summary>
        public void Refresh(float dt)
        {
            if (root == null || game == null) return;
            if (!cached) { home = root.transform.localScale; cached = true; }
            EnemyTower t = game.tower;
            for (int i = 0; bosses != null && i < bosses.Length; i++)
            {
                EnemyTower b = bosses[i];
                if (b != null && b != t && b.visual != null && b.visual.gameObject.activeSelf) b.visual.gameObject.SetActive(false);
            }
            bool on = t != null && t.boss != null && !t.Destroyed && !(game.hud != null && game.hud.EndCardShown) && !game.Transitioning;
            if (root.activeSelf != on) root.SetActive(on);
            if (!on) { last = null; return; }

            float k = t.maxHp > 0 ? Mathf.Clamp01((float)t.Hp / t.maxHp) : 0f;
            if (t != last)
            {
                last = t;
                lastHp = t.Hp;
                shownK = trailK = k;
                trailWait = 0f;
                if (levelText != null) levelText.text = "LVL " + (game.LevelIndex + 1);
            }
            if (t.Hp != lastHp)
            {
                lastHp = t.Hp;
                trailWait = trailDelay;
                punch = 1f;
            }
            shownK = k;
            if (trailWait > 0f) trailWait -= dt;
            else trailK = Mathf.Max(shownK, trailK - trailSpeed * dt);
            if (trailK < shownK) trailK = shownK;

            if (fill != null) fill.anchorMax = new Vector2(shownK, 1f);
            if (trail != null) trail.anchorMax = new Vector2(trailK, 1f);
            if (hpText != null) hpText.text = FormatBossHp(t.Hp);

            punch = Mathf.Max(0f, punch - dt * 6f);
            root.transform.localScale = home * (1f + punch * 0.04f);
        }

        /// <summary>30000 shows as 30.00K, as in the game; under 1,000 shows in full.</summary>
        public static string FormatBossHp(int hp)
        {
            if (hp < 1000) return hp.ToString();
            int hundredths = hp / 10;
            int whole = hundredths / 100;
            int frac = hundredths % 100;
            return whole + "." + (frac < 10 ? "0" : "") + frac + "K";
        }
    }
}
