using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// The giant boss of the last round. It idles (baked animation frames plus breathing), and when its
    /// round begins it leaps, lands with a slam and roars. Its HP, hits and destruction belong to the
    /// <see cref="EnemyTower"/> on the same object; this only animates the model.
    /// </summary>
    public class Boss : MonoBehaviour
    {
        public MeshFilter meshFilter;
        public Mesh[] idleFrames;
        [Tooltip("Played once for the roar (the model's attack animation).")]
        public Mesh[] roarFrames;
        [Tooltip("Speed of the boss's idle animation (frames per second).")]
        public float idleFps = 10f;
        [Tooltip("Speed of the boss's roar animation (frames per second).")]
        public float roarFps = 16f;
        [Tooltip("The model's root: lifted for the leap and scaled for breathing and squash.")]
        public Transform body;

        [Header("Intro")]
        [Tooltip("How high the boss jumps when it arrives.")]
        public float leapHeight = 5f;
        [Tooltip("Seconds the boss's arrival jump takes.")]
        public float leapTime = 0.6f;
        [Tooltip("Seconds between landing and the roar.")]
        public float roarDelay = 0.3f;
        [Tooltip("Seconds the roar lasts (screen shake and BOSS FIGHT banner).")]
        public float roarTime = 1.1f;

        [Header("Clips (a skinned model sampled each step instead of baked frames)")]
        public GameObject animRoot;
        public AnimationClip idleClip;
        public AnimationClip roarClip;
        [Tooltip("Played now and then while the boss fights (casting a spell).")]
        public AnimationClip castClip;
        public float castEvery = 0f;
        [Tooltip("Baked frames of the spell (instead of castClip).")]
        public Mesh[] castFrames;
        public float castFps = 5f;
        float castT = -1f;

        /// <summary>Advances the spell timer; true while the spell plays.</summary>
        bool TickCast(float dt)
        {
            if (castT >= 0f)
            {
                castT += dt;
                if (castT < castFrames.Length / castFps) return true;
                castT = -1f;
                return false;
            }
            castClock += dt;
            if (castClock >= castEvery) { castClock = 0f; castT = 0f; return true; }
            return false;
        }
        float castClock;

        public bool IntroPlaying { get { return introT >= 0f; } }

        float t;
        float introT = -1f;
        bool landedEvent;
        bool roarEvent;
        bool landedFired;
        bool roarFired;
        Vector3 homeScale = Vector3.one;
        Vector3 homePos;
        bool cached;

        void Cache()
        {
            if (cached || body == null) return;
            cached = true;
            homeScale = body.localScale;
            homePos = body.localPosition;
        }

        public void ResetBoss()
        {
            Cache();
            t = 0f;
            introT = -1f;
            castT = -1f;
            castClock = 0f;
            landedEvent = roarEvent = landedFired = roarFired = false;
            if (body != null)
            {
                body.localPosition = homePos;
                body.localScale = homeScale;
            }
            SetFrame(idleFrames, 0);
        }

        /// <summary>Leap, slam and roar.</summary>
        public void PlayIntro()
        {
            Cache();
            introT = 0f;
            landedFired = roarFired = false;
        }

        /// <summary>True once, on the frame the boss lands.</summary>
        public bool TakeLanded()
        {
            bool b = landedEvent;
            landedEvent = false;
            return b;
        }

        /// <summary>True once, when the roar starts.</summary>
        public bool TakeRoar()
        {
            bool b = roarEvent;
            roarEvent = false;
            return b;
        }

        public void Tick(float dt)
        {
            Cache();
            t += dt;
            if (body == null) return;
            Vector3 pos = homePos;
            Vector3 scale = homeScale;
            bool roaring = false;
            float roarK = 0f;

            if (introT >= 0f)
            {
                introT += dt;
                if (introT < leapTime)
                {
                    float k = introT / leapTime;
                    // A quick crouch, then up and down in an arc, stretched while airborne.
                    float crouch = k < 0.18f ? Mathf.Sin(k / 0.18f * Mathf.PI) : 0f;
                    float air = k < 0.18f ? 0f : (k - 0.18f) / 0.82f;
                    pos.y += 4f * air * (1f - air) * leapHeight;
                    float stretch = air > 0f ? Mathf.Sin(air * Mathf.PI) * 0.12f : 0f;
                    scale = Scaled(1f + crouch * 0.14f - stretch * 0.5f, 1f - crouch * 0.18f + stretch);
                }
                else
                {
                    if (!landedFired)
                    {
                        landedFired = true;
                        landedEvent = true;
                    }
                    float after = introT - leapTime;
                    float land = Mathf.Clamp01(after / 0.3f);
                    float squash = Mathf.Sin(land * Mathf.PI) * (1f - land) * 0.5f;
                    scale = Scaled(1f + squash * 0.5f, 1f - squash * 0.7f);
                    float r = after - roarDelay;
                    if (r >= 0f)
                    {
                        if (!roarFired)
                        {
                            roarFired = true;
                            roarEvent = true;
                        }
                        roarK = r / roarTime;
                        if (roarK < 1f)
                        {
                            roaring = true;
                            float swell = Mathf.Sin(Mathf.Clamp01(roarK * 3f) * Mathf.PI * 0.5f) * (1f - roarK);
                            scale = Scaled(1f + swell * 0.1f, 1f + swell * 0.12f);
                            pos.x += Mathf.Sin(t * 60f) * 0.04f * (1f - roarK);
                        }
                        else
                        {
                            introT = -1f;
                        }
                    }
                }
            }
            else
            {
                float breathe = Mathf.Sin(t * 2.4f);
                scale = Scaled(1f - breathe * 0.012f, 1f + breathe * 0.025f);
            }

            body.localPosition = pos;
            body.localScale = scale;
            if (animRoot != null)
            {
                if (roaring && roarClip != null) { roarClip.SampleAnimation(animRoot, Mathf.Min(roarClip.length * 0.999f, roarK * roarClip.length)); return; }
                if (introT < 0f && castClip != null && castEvery > 0f)
                {
                    if (castT >= 0f)
                    {
                        castT += dt;
                        if (castT < castClip.length) { castClip.SampleAnimation(animRoot, castT); return; }
                        castT = -1f;
                    }
                    else
                    {
                        castClock += dt;
                        if (castClock >= castEvery) { castClock = 0f; castT = 0f; }
                    }
                }
                if (idleClip != null) idleClip.SampleAnimation(animRoot, Mathf.Repeat(t, idleClip.length));
                return;
            }
            if (roaring && roarFrames != null && roarFrames.Length > 0)
                SetFrame(roarFrames, Mathf.Min(roarFrames.Length - 1, Mathf.FloorToInt(roarK * roarFrames.Length)));
            else if (introT < 0f && castFrames != null && castFrames.Length > 0 && castEvery > 0f && TickCast(dt))
                SetFrame(castFrames, Mathf.Min(castFrames.Length - 1, Mathf.FloorToInt(castT * castFps)));
            else if (idleFrames != null && idleFrames.Length > 0)
                SetFrame(idleFrames, Mathf.FloorToInt(t * idleFps) % idleFrames.Length);
        }

        Vector3 Scaled(float xz, float y)
        {
            return new Vector3(homeScale.x * xz, homeScale.y * y, homeScale.z * xz);
        }

        void SetFrame(Mesh[] frames, int i)
        {
            if (meshFilter == null || frames == null || frames.Length == 0) return;
            Mesh m = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
            if (m != null && meshFilter.sharedMesh != m) meshFilter.sharedMesh = m;
        }
    }
}
