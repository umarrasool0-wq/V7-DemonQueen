using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// A wall across the track with a "N / required" counter. Units pile up against it, and the counter
    /// shows how many are pushing: the units in the zone just in front of it (its highest value so far,
    /// so it never counts down). When the counter fills, the wall tips forward and lies flat, and the
    /// crowd runs over it.
    /// </summary>
    public class PushBarrier : MonoBehaviour
    {
        public int required = 80;
        public float width = 8f;
        public float thickness = 0.7f;
        public float height = 1.6f;
        [Tooltip("How far in front of the wall a unit counts as pushing.")]
        public float zoneDepth = 4f;
        public float fallTime = 0.45f;

        [Header("Visual (set up by the scene builder)")]
        [Tooltip("Pivot on the wall's far bottom edge; it rotates 90 degrees to lay the wall flat.")]
        public Transform hinge;
        public Text counterText;
        public GameObject counterRoot;

        public int Progress { get; private set; }
        public bool IsOpen { get; private set; }
        public float FallProgress { get { return fall; } }
        /// <summary>True once the wall lies flat.</summary>
        public bool Landed { get { return fall >= 1f; } }

        public float CenterX { get { return transform.position.x; } }
        public float FrontZ { get { return transform.position.z - thickness * 0.5f; } }
        public float BackZ { get { return transform.position.z + thickness * 0.5f; } }
        public float MinX { get { return transform.position.x - width * 0.5f; } }
        public float MaxX { get { return transform.position.x + width * 0.5f; } }

        float fall;

        public void ResetBarrier()
        {
            Progress = 0;
            IsOpen = false;
            fall = 0f;
            if (hinge != null) hinge.localRotation = Quaternion.identity;
            if (counterRoot != null) counterRoot.SetActive(true);
            UpdateLabel();
        }

        /// <summary>Called by the crowd every frame with the number of units in the push zone.</summary>
        public bool ReportPushing(int count)
        {
            if (IsOpen) return false;
            if (count > Progress)
            {
                Progress = Mathf.Min(count, required);
                UpdateLabel();
            }
            if (Progress >= required)
            {
                IsOpen = true;
                if (counterRoot != null) counterRoot.SetActive(false);
                return true;
            }
            return false;
        }

        public bool InZone(Vector2 p)
        {
            return p.x >= MinX && p.x <= MaxX && p.y <= FrontZ && p.y >= FrontZ - zoneDepth;
        }

        /// <summary>Height of the fallen wall under a point, so units walk over it.</summary>
        public float GroundHeight(Vector2 p)
        {
            if (fall <= 0f || p.x < MinX || p.x > MaxX) return 0f;
            if (p.y < BackZ || p.y > BackZ + height) return 0f;
            return thickness * fall;
        }

        public void Tick(float dt)
        {
            if (!IsOpen || fall >= 1f) return;
            fall = Mathf.Min(1f, fall + dt / Mathf.Max(0.01f, fallTime));
            if (hinge != null) hinge.localRotation = Quaternion.Euler(90f * fall * fall, 0f, 0f);
        }

        void UpdateLabel()
        {
            if (counterText != null) counterText.text = Progress + "/" + required;
        }
    }
}
