using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// V6: a side lane of reward crates with blocker crates between them, as in the horde reference video.
    /// The row waits while an unbroken blocker sits at the lane mouth (gateZ). Break it and the row slides down
    /// until the next blocker reaches the mouth; the reward crates that passed the mouth slide on to the cannon.
    /// Each reward that reaches the bottom either adds a cannon (+1; once all extra cannons are out it speeds up the
    /// fire rate instead) or adds a burst of blue mobs (+99).
    /// </summary>
    public class PlusConveyor : MonoBehaviour
    {
        public enum Reward { AddCannon, AddMobs }

        [Tooltip("What a reward crate gives when it reaches the bottom.")]
        public Reward reward = Reward.AddCannon;
        [Tooltip("AddMobs: how many blue mobs one crate adds.")]
        public int mobs = 99;
        [Tooltip("The lane's items, nearest first: blocker crates (with a Crate) and reward crates (without).")]
        public Transform[] items;
        [Tooltip("Slide speed (m/s).")]
        public float speed = 3.4f;
        [Tooltip("World Z of the lane mouth, where a blocker stops the row.")]
        public float gateZ = 6.9f;
        [Tooltip("World Z where a reward crate is used up (near the cannon).")]
        public float collectZ = 0.8f;
        [Tooltip("AddCannon: fire-rate bonus per crate once all extra cannons are out, and its cap.")]
        public float rateStep = 0.05f, rateCap = 1.8f;
        [Tooltip("A blocker sits slim in its lane (laneX, laneWidth) and widens into the road at the mouth (mouthX, mouthWidth), so it is easy to hit there.")]
        public float laneX = -4.25f, laneWidth = 1.2f, mouthX = -3.55f, mouthWidth = 2.6f;

        Vector3[] home;
        Crate[] crates;
        Vector3[] visHome, labelHome;

        /// <summary>True while an unbroken blocker holds the row at the lane mouth.</summary>
        public bool WaitingAtGate { get; private set; }
        /// <summary>True once the first blocker is broken (the row has started moving).</summary>
        public bool Running { get; private set; }
        public int Collected { get; private set; }

        void Cache()
        {
            if (home != null || items == null) return;
            home = new Vector3[items.Length];
            crates = new Crate[items.Length];
            visHome = new Vector3[items.Length];
            labelHome = new Vector3[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                home[i] = items[i].localPosition;
                crates[i] = items[i].GetComponent<Crate>();
                if (crates[i] != null && crates[i].visual != null) visHome[i] = crates[i].visual.localScale;
                Transform face = LabelFace(crates[i]);
                if (face != null) labelHome[i] = face.localScale;
            }
        }

        public void ResetConveyor()
        {
            Cache();
            Running = false;
            WaitingAtGate = true;
            Collected = 0;
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                items[i].localPosition = home[i];
                items[i].gameObject.SetActive(true);
                Shape(i);
            }
        }

        static Transform LabelFace(Crate c)
        {
            return c != null && c.label != null ? c.label.transform.parent : null;
        }

        /// <summary>Slim in the lane, wide at the mouth (and below it).</summary>
        void Shape(int i)
        {
            Crate c = crates[i];
            if (c == null) return;
            Transform it = items[i];
            float k = Mathf.Clamp01((it.position.z - gateZ) / 1.5f);
            float w = Mathf.Lerp(mouthWidth, laneWidth, k);
            Vector3 p = it.position;
            p.x = Mathf.Lerp(mouthX, laneX, k);
            it.position = p;
            c.width = w;
            if (c.visual != null && visHome[i].x > 0f)
            {
                c.visual.localScale = new Vector3(w, visHome[i].y, visHome[i].z);
                Transform face = LabelFace(c);
                if (face != null && labelHome[i].x != 0f)
                {
                    Vector3 ls = labelHome[i];
                    ls.x *= visHome[i].x / w; // keep the digits' shape
                    face.localScale = ls;
                }
            }
        }

        public void Tick(float dt, CrowdGame game)
        {
            Cache();
            if (items == null || crates == null) return;

            // The first unbroken blocker still at or above the mouth holds the row.
            Transform front = null;
            for (int i = 0; i < items.Length; i++)
            {
                if (crates[i] == null || items[i] == null || crates[i].Broken) continue;
                front = items[i];
                break;
            }
            float rowMove = speed * dt;
            if (front != null) rowMove = Mathf.Min(rowMove, Mathf.Max(0f, front.position.z - gateZ));
            WaitingAtGate = front != null && front.position.z <= gateZ + 0.01f;
            if (!WaitingAtGate) Running = true;

            for (int i = 0; i < items.Length; i++)
            {
                Transform it = items[i];
                if (it == null || !it.gameObject.activeSelf) continue;
                Vector3 p = it.position;
                bool past = p.z < gateZ - 0.01f; // past the mouth: slides on freely
                p.z -= past ? speed * dt : rowMove;
                it.position = p;
                if (crates[i] != null)
                {
                    Shape(i);
                    // A broken blocker slides away with the row; hide it once it is well past the mouth.
                    if (crates[i].Broken && p.z < gateZ - 3f) it.gameObject.SetActive(false);
                    continue;
                }
                if (p.z > collectZ) continue;
                it.gameObject.SetActive(false);
                Collected++;
                Give(game, p);
            }
        }

        void Give(CrowdGame game, Vector3 at)
        {
            Cannon c = game.cannon;
            if (c == null) return;
            Color green = new Color(0.35f, 1f, 0.4f), gold = new Color(1f, 0.8f, 0.2f);
            if (reward == Reward.AddCannon)
            {
                if (!c.AddCannon()) c.rateBonus = Mathf.Min(rateCap, c.rateBonus + rateStep);
                if (game.hud != null) game.hud.Pop(c.transform.position + Vector3.up * 2.2f, "+1", green, 1.1f);
                if (game.fx != null)
                {
                    game.fx.Play(Sound.Charged, 1.3f, 0.5f);
                    game.fx.Sparks(c.transform.position + Vector3.up, green, 8);
                }
                return;
            }
            // +99: a burst of blue mobs out of the right side, running up the road.
            Crowd crowd = game.crowd;
            if (crowd != null)
            {
                float hw = game.trackHalfWidth - 0.4f;
                for (int k = 0; k < mobs; k++)
                {
                    Vector2 p = new Vector2(Mathf.Clamp(Random.Range(-hw, hw), -hw, hw), c.MuzzleZ + Random.Range(0f, 2.5f));
                    Vector2 v = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(7f, 11f));
                    crowd.Spawn(p, v, 0, 0.5f);
                }
            }
            if (game.hud != null) game.hud.Pop(new Vector3(2.5f, 2.2f, at.z + 1.5f), "+99", gold, 1.3f);
            if (game.fx != null)
            {
                game.fx.Play(Sound.Charged, 1.0f, 0.6f);
                game.fx.Sparks(new Vector3(2.5f, 1f, at.z + 1f), gold, 12);
            }
        }
    }
}
