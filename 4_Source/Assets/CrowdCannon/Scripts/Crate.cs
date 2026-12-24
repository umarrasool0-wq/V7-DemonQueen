using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// A numbered block on the track. Every player unit that runs into it is used up and counts it
    /// down by one; enemies just walk round it.
    /// Break: at 0 the block pops. With <see cref="upgradeCannon"/>, the item on top flies to the cannon
    /// and upgrades it (the "10" crate in the video).
    /// Push: each hit shoves the block forward; at 0 it slides into the pit in front of it and fills
    /// it, so the lane opens (the "PUSH 150" block). Enemies that walk into the open pit fall in.
    /// </summary>
    public class Crate : MonoBehaviour
    {
        public enum Kind { Break, Push }

        [Tooltip("Break: a crate shot to pieces (gives its reward). Push: a block that soaks up units.")]
        public Kind kind = Kind.Break;
        [Tooltip("Hits needed. Shown on the block.")]
        public int count = 10;
        [Tooltip("Size on the ground, across (X) and along (Z) the track.")]
        public float width = 2.6f;
        [Tooltip("Size of the crate along the bridge.")]
        public float depth = 1.2f;
        [Tooltip("Break: the item on top upgrades the cannon when the block pops.")]
        public bool upgradeCannon;
        [Tooltip("V8: cannons added beside yours when the crate breaks.")]
        public int addCannons;

        [Header("Push")]
        [Tooltip("How far forward the block has moved by the time the count reaches 0.")]
        public float pushDistance = 1.5f;
        [Tooltip("Height of the block: it sinks this far into the pit, so its top ends level with the deck.")]
        public float height = 1.1f;

        [Header("Visual (set up by the scene builder)")]
        public Transform visual;
        public Text label;
        public Transform topItem;
        public Transform pit;

        public int Count { get; private set; }
        public bool Broken { get; private set; }
        /// <summary>Blocks units: not broken yet.</summary>
        public bool Solid { get { return !Broken; } }
        /// <summary>The item reached the cannon this frame (read once by the game).</summary>
        public bool ItemArrived { get; private set; }
        public float Offset { get; private set; }

        public float MinX { get { return transform.position.x - width * 0.5f; } }
        public float MaxX { get { return transform.position.x + width * 0.5f; } }
        public float MinZ { get { return transform.position.z + Offset - depth * 0.5f; } }
        public float MaxZ { get { return transform.position.z + Offset + depth * 0.5f; } }
        /// <summary>The pit (Push only) sits right past where the block stops: one block long.</summary>
        public float PitMinZ { get { return transform.position.z + pushDistance + depth * 0.5f; } }
        public float PitMaxZ { get { return PitMinZ + depth; } }

        float pulse;
        float breakT = -1f;
        float flyT = -1f;
        Vector3 flyFrom;
        Vector3 flyTo;
        Vector3 visualHome = Vector3.one;
        Vector3 visualPos;
        Vector3 itemHome;
        Vector3 itemScale = Vector3.one;
        bool cached;

        void Cache()
        {
            if (cached) return;
            cached = true;
            if (visual != null) { visualHome = visual.localScale; visualPos = visual.localPosition; }
            if (topItem != null) { itemHome = topItem.localPosition; itemScale = topItem.localScale; }
        }

        public void ResetCrate()
        {
            Cache();
            Count = count;
            Broken = false;
            ItemArrived = false;
            Offset = 0f;
            pulse = 0f;
            breakT = -1f;
            flyT = -1f;
            if (visual != null)
            {
                visual.gameObject.SetActive(true);
                visual.localScale = visualHome;
                visual.localPosition = visualPos;
            }
            if (topItem != null)
            {
                topItem.gameObject.SetActive(true);
                topItem.localPosition = itemHome;
                topItem.localScale = itemScale;
                topItem.localRotation = Quaternion.identity;
            }
            if (label != null) label.gameObject.SetActive(true);
            UpdateLabel();
        }

        /// <summary>Counts the block down. Returns true if this hit finished it.</summary>
        public bool Hit(int n)
        {
            if (Broken || n <= 0) return false;
            Count = Mathf.Max(0, Count - n);
            pulse = 1f;
            UpdateLabel();
            if (Count > 0) return false;
            Broken = true;
            breakT = 0f;
            if (label != null) label.gameObject.SetActive(false);
            return true;
        }

        /// <summary>True if p is over the open pit (Push blocks before they fill it).</summary>
        public bool InPit(Vector2 p)
        {
            if (kind != Kind.Push || breakT >= 0.35f) return false;
            return p.x > MinX && p.x < MaxX && p.y > PitMinZ && p.y < PitMaxZ;
        }

        /// <summary>Sends the item on top flying to <paramref name="target"/> (world).</summary>
        public void SendItemTo(Vector3 target)
        {
            if (topItem == null) { ItemArrived = true; return; }
            flyFrom = topItem.position;
            flyTo = target;
            flyT = 0f;
        }

        /// <summary>Reads (and clears) the item-arrived flag.</summary>
        public bool TakeItem()
        {
            if (!ItemArrived) return false;
            ItemArrived = false;
            return true;
        }

        public Vector3 TopPoint { get { return topItem != null ? topItem.position : transform.position + Vector3.up * 1.5f; } }

        public void Tick(float dt)
        {
            Cache();
            if (kind == Kind.Push && !Broken)
            {
                float target = count > 0 ? pushDistance * (1f - (float)Count / count) : 0f;
                Offset = Mathf.MoveTowards(Offset, target, dt * 6f);
            }
            pulse = Mathf.Max(0f, pulse - dt * 7f);

            if (visual != null)
            {
                Vector3 s = visualHome;
                Vector3 p = visualPos + new Vector3(0f, 0f, Offset);
                if (breakT >= 0f)
                {
                    breakT += dt;
                    if (kind == Kind.Break)
                    {
                        float k = Mathf.Clamp01(breakT / 0.25f);
                        float grow = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                        s = visualHome * grow * (1f - k);
                        if (k >= 1f && visual.gameObject.activeSelf) visual.gameObject.SetActive(false);
                    }
                    else
                    {
                        // Slide over the pit, then drop in so the top is level with the deck.
                        float k1 = Mathf.Clamp01(breakT / 0.3f);
                        float k2 = Mathf.Clamp01((breakT - 0.25f) / 0.25f);
                        Offset = pushDistance + depth * (1f - (1f - k1) * (1f - k1));
                        p = visualPos + new Vector3(0f, -height * k2 * k2, Offset);
                    }
                }
                else if (pulse > 0f)
                {
                    float q = 1f + pulse * 0.06f;
                    s = new Vector3(visualHome.x * q, visualHome.y / q, visualHome.z * q);
                }
                visual.localScale = s;
                visual.localPosition = p;
            }

            if (topItem != null && topItem.gameObject.activeSelf)
            {
                if (flyT >= 0f)
                {
                    flyT += dt;
                    float k = Mathf.Clamp01(flyT / 0.55f);
                    Vector3 at = Vector3.Lerp(flyFrom, flyTo, k);
                    at.y += Mathf.Sin(k * Mathf.PI) * 3f;
                    topItem.position = at;
                    topItem.localRotation = Quaternion.Euler(0f, k * 360f, 0f);
                    topItem.localScale = itemScale * Mathf.Lerp(1f, 0.8f, k);
                    if (k >= 1f)
                    {
                        flyT = -1f;
                        topItem.gameObject.SetActive(false);
                        ItemArrived = true;
                    }
                }
                else if (breakT < 0f)
                {
                    // Idle bob and spin on top of the block.
                    topItem.localPosition = itemHome + new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.08f, Offset);
                }
                else if (kind == Kind.Break && !upgradeCannon)
                {
                    float k = Mathf.Clamp01(breakT / 0.3f);
                    topItem.localScale = itemScale * (1f - k);
                    if (k >= 1f) topItem.gameObject.SetActive(false);
                }
            }
        }

        void UpdateLabel()
        {
            if (label != null) label.text = Count.ToString();
        }
    }
}
