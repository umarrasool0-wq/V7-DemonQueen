using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// A pipe lying along the track. Player units that run into its mouth (the end facing the cannon)
    /// vanish inside, travel through it out of the enemies' reach, and pop out of the far end
    /// <see cref="travelTime"/> seconds later, still moving up the track. Enemies can't use it.
    /// The pipe's body is solid: give it a <see cref="Wall"/> the same size (the scene builder does).
    /// The transform sits at the centre of the mouth; the pipe runs <see cref="length"/> along +Z.
    /// </summary>
    public class Tunnel : MonoBehaviour
    {
        [Tooltip("Width of the opening, across the track.")]
        public float width = 1.3f;
        [Tooltip("From the mouth to the exit, along the track.")]
        public float length = 9f;
        [Tooltip("Seconds a unit spends inside.")]
        public float travelTime = 0.9f;
        [Tooltip("How far in front of the mouth units get pulled in.")]
        public float mouthDepth = 0.5f;
        [Tooltip("Sideways offset of the exit from the mouth (an arched pipe can come down in another lane).")]
        public float exitOffsetX = 0f;
        [Tooltip("Direction units run when they come out of the exit (x across, y along the track).")]
        public Vector2 exitHeading = new Vector2(0f, 1f);
        [Tooltip("Height of the exit above the track: units drop out of it.")]
        public float exitHeight = 0f;

        [Header("Visual (set up by the scene builder)")]
        public Transform body;
        public Transform mouthRing;
        public Transform exitRing;

        public float X { get { return transform.position.x; } }
        public float MouthZ { get { return transform.position.z; } }
        public float ExitZ { get { return transform.position.z + length; } }
        public float ExitX { get { return X + exitOffsetX; } }
        public Vector2 MouthPoint { get { return new Vector2(X, MouthZ + 0.3f); } }
        public int Swallowed { get; private set; }
        public int Delivered { get; private set; }
        public int Inside { get { return count; } }

        const int Capacity = 1024;
        readonly float[] due = new float[Capacity];
        readonly int[] masks = new int[Capacity];
        int head;
        int count;
        float clock;
        float gulp;
        float burp;
        Vector3 bodyHome = Vector3.one;
        Vector3 mouthHome = Vector3.one;
        Vector3 exitHome = Vector3.one;
        bool cached;

        void Cache()
        {
            if (cached) return;
            cached = true;
            if (body != null) bodyHome = body.localScale;
            if (mouthRing != null) mouthHome = mouthRing.localScale;
            if (exitRing != null) exitHome = exitRing.localScale;
        }

        public void ResetTunnel()
        {
            Cache();
            head = 0;
            count = 0;
            clock = 0f;
            gulp = 0f;
            burp = 0f;
            Swallowed = 0;
            Delivered = 0;
            ApplyVisual();
        }

        /// <summary>True if a unit at p is close enough to the mouth to go in.</summary>
        public bool InMouth(Vector2 p)
        {
            float hw = width * 0.5f;
            return p.x >= X - hw && p.x <= X + hw && p.y >= MouthZ - mouthDepth && p.y <= MouthZ + 0.4f;
        }

        /// <summary>A unit went in, carrying the gates it has already passed.</summary>
        public bool Enqueue(int gateMask)
        {
            if (count >= Capacity) return false;
            int k = (head + count) % Capacity;
            due[k] = clock + travelTime;
            masks[k] = gateMask;
            count++;
            Swallowed++;
            gulp = 1f;
            return true;
        }

        /// <summary>Lets out the units whose trip is over. If the army is full they wait inside.</summary>
        public void Tick(float dt, Crowd crowd)
        {
            Cache();
            clock += dt;
            int released = 0;
            while (count > 0 && due[head] <= clock && crowd != null && released < 12)
            {
                Vector2 dir = exitHeading.sqrMagnitude > 0.0001f ? exitHeading.normalized : Vector2.up;
                Vector2 side = new Vector2(dir.y, -dir.x);
                Vector2 at = new Vector2(ExitX, ExitZ) + dir * 0.35f + side * Random.Range(-0.3f, 0.3f) * width;
                Vector2 vel = dir * crowd.speed * 1.2f + side * Random.Range(-0.4f, 0.4f);
                if (!crowd.Spawn(at, vel, masks[head], 0.8f, exitHeight)) break;
                head = (head + 1) % Capacity;
                count--;
                Delivered++;
                released++;
                burp = 1f;
            }
            gulp = Mathf.Max(0f, gulp - dt * 6f);
            burp = Mathf.Max(0f, burp - dt * 6f);
            ApplyVisual();
        }

        void ApplyVisual()
        {
            // The pipe bulges a little as units go in and come out.
            if (mouthRing != null) mouthRing.localScale = mouthHome * (1f + gulp * 0.15f);
            if (exitRing != null) exitRing.localScale = exitHome * (1f + burp * 0.15f);
            if (body != null) body.localScale = new Vector3(bodyHome.x * (1f + (gulp + burp) * 0.03f), bodyHome.y, bodyHome.z);
        }
    }
}
