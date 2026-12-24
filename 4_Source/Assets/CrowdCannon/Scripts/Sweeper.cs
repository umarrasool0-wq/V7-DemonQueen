using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// A bar that swings round a post: it lies across a lane (closed), swings up out of the way (open),
    /// waits, and swings back. Units it touches are shoved off it, so a closed bar holds the crowd back
    /// and a closing bar sweeps them aside. Angles are on the ground: 0 points along +X, 90 up the
    /// track (+Z), 180 along -X.
    /// </summary>
    public class Sweeper : MonoBehaviour
    {
        [Tooltip("Length of the swinging bar.")]
        public float length = 3.9f;
        [Tooltip("Thickness of the swinging bar.")]
        public float thickness = 0.36f;
        [Tooltip("Bar angle when it blocks the lane (degrees).")]
        public float closedAngle = 180f;
        [Tooltip("Bar angle when the lane is open (degrees).")]
        public float openAngle = 90f;
        [Tooltip("Seconds the bar stays closed.")]
        public float holdClosed = 1.5f;
        [Tooltip("Seconds the bar stays open.")]
        public float holdOpen = 1.2f;
        [Tooltip("Seconds one swing takes.")]
        public float swingTime = 0.45f;
        [Tooltip("Rotates round Y at the post; its +X runs along the bar.")]
        public Transform arm;
        [Tooltip("V5 spinner: when not 0, the bar turns round and round at this many degrees per second (closed/open times are ignored).")]
        public float spinSpeed = 0f;

        public float Angle { get; private set; }
        public bool IsClosed { get { return Mathf.Abs(Mathf.DeltaAngle(Angle, closedAngle)) < 1f; } }
        public Vector2 Pivot { get { return new Vector2(transform.position.x, transform.position.z); } }

        float t;

        public void ResetSweeper()
        {
            t = 0f;
            Angle = closedAngle;
            Apply();
        }

        public void Tick(float dt)
        {
            if (spinSpeed != 0f)
            {
                t += dt;
                Angle = Mathf.Repeat(closedAngle + spinSpeed * t, 360f);
                Apply();
                return;
            }
            float cycle = holdClosed + swingTime + holdOpen + swingTime;
            t = (t + dt) % cycle;
            float k;
            if (t < holdClosed) k = 0f;
            else if (t < holdClosed + swingTime) k = Smooth((t - holdClosed) / swingTime);
            else if (t < holdClosed + swingTime + holdOpen) k = 1f;
            else k = 1f - Smooth((t - holdClosed - swingTime - holdOpen) / swingTime);
            Angle = Mathf.Lerp(closedAngle, openAngle, k);
            Apply();
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Apply()
        {
            if (arm != null) arm.localRotation = Quaternion.Euler(0f, -Angle, 0f);
        }

        /// <summary>Moves a circle of radius r at p off the bar. from: where it was at the start of the frame.</summary>
        public bool Collide(ref Vector2 p, Vector2 from, float r)
        {
            Vector2 c = Pivot;
            float a = Angle * Mathf.Deg2Rad;
            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            Vector2 d = p - c;
            if (d.sqrMagnitude > (length + r + 0.5f) * (length + r + 0.5f)) return false;
            Vector2 df = from - c;
            Vector2 local = new Vector2(d.x * cs + d.y * sn, -d.x * sn + d.y * cs);
            Vector2 localFrom = new Vector2(df.x * cs + df.y * sn, -df.x * sn + df.y * cs);
            float h = thickness * 0.5f;
            if (!Crowd.PushOutOfBox(ref local, localFrom, -h, length, -h, h, r, false, 0)) return false;
            p = c + new Vector2(local.x * cs - local.y * sn, local.x * sn + local.y * cs);
            return true;
        }
    }
}
