using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// Multiplier gate: every unit that runs through it for the first time comes out as
    /// <see cref="multiplier"/> units (x2 = the unit plus one copy). Copies never trigger the same gate
    /// again, but they do trigger the gates further on. Set <see cref="moveRange"/> above 0 to make the
    /// gate slide left and right.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [Tooltip("How many units come out per unit that goes in. 0 makes a skull gate that knocks units out.")]
        [Min(0)] public int multiplier = 2;
        [Tooltip("Width across the track, in world units.")]
        public float width = 3.4f;
        [Tooltip("Depth along the track, in world units.")]
        public float depth = 0.6f;

        [Header("Sliding (0 = still)")]
        [Tooltip("How far the gate slides left and right. 0 = it stays still.")]
        public float moveRange = 0f;
        [Tooltip("How fast a sliding gate moves.")]
        public float moveSpeed = 1.4f;

        [Header("Visual (set up by the scene builder)")]
        public Transform panel;
        public Transform postLeft;
        public Transform postRight;
        public Transform topBar;
        public Text label;
        [Tooltip("A model used as the gate (the panel and posts are then not used). Pulses when units pass.")]
        public Transform model;
        [Tooltip("Glass panel (Playable/Glass) that flashes when units pass.")]
        public Renderer glass;
        [Tooltip("Text shown instead of x<multiplier> (for example BONUS). Empty: x<multiplier>.")]
        public string labelOverride = "";
        [Tooltip("Height of the gate's glass panel.")]
        public float panelHeight = 0.9f;
        [Tooltip("Thickness of the gate's glass panel.")]
        public float panelThickness = 0.1f;
        [Tooltip("Height of the gate's posts.")]
        public float postHeight = 1.05f;

        /// <summary>Bit index in each unit's "gates passed" mask. Assigned by CrowdGame.</summary>
        [HideInInspector] public int index;

        public int Passes { get; private set; }
        public float X { get { return transform.position.x; } }
        public float Z { get { return transform.position.z; } }

        Vector3 basePos;
        bool hasBase;
        Vector3 modelHome = Vector3.one;
        bool modelCached;
        MaterialPropertyBlock block;
        float lastFlash = -1f;

        /// <summary>A skull gate: units that run through are knocked out.</summary>
        public bool Kills { get { return multiplier <= 0; } }
        float moveT;
        float pulse;

        public void Setup()
        {
            if (!hasBase)
            {
                basePos = transform.localPosition;
                hasBase = true;
            }
            ApplyVisual();
            ResetGate();
        }

        public void ResetGate()
        {
            Passes = 0;
            moveT = 0f;
            pulse = 0f;
            if (hasBase) transform.localPosition = basePos;
            UpdatePanel();
        }

        public bool Contains(Vector2 p)
        {
            return Mathf.Abs(p.x - transform.position.x) <= width * 0.5f && Mathf.Abs(p.y - transform.position.z) <= depth * 0.5f;
        }

        public void OnUnitPassed()
        {
            Passes++;
            pulse = 1f;
        }

        public void Tick(float dt)
        {
            if (moveRange > 0f && hasBase)
            {
                moveT += dt * moveSpeed;
                Vector3 p = basePos;
                p.x += Mathf.Sin(moveT) * moveRange;
                transform.localPosition = p;
            }
            if (pulse > 0f)
            {
                pulse = Mathf.Max(0f, pulse - dt * 5f);
                UpdatePanel();
            }
        }

        /// <summary>Sizes the panel, posts and label to width and depth. Also on the component's context menu.</summary>
        [ContextMenu("Apply Size")]
        public void ApplyVisual()
        {
            if (label != null) label.text = labelOverride.Length > 0 ? labelOverride : Kills ? "" : "x" + multiplier;
            if (postLeft != null) { postLeft.localScale = new Vector3(0.18f, postHeight, 0.18f); postLeft.localPosition = new Vector3(-width * 0.5f, postHeight * 0.5f, 0f); }
            if (postRight != null) { postRight.localScale = new Vector3(0.18f, postHeight, 0.18f); postRight.localPosition = new Vector3(width * 0.5f, postHeight * 0.5f, 0f); }
            if (topBar != null) { topBar.localScale = new Vector3(width + 0.18f, 0.14f, 0.2f); topBar.localPosition = new Vector3(0f, postHeight, 0f); }
            UpdatePanel();
        }

        void UpdatePanel()
        {
            if (label != null) label.rectTransform.localScale = Vector3.one * (1f + pulse * 0.16f);
            if (glass != null && Mathf.Abs(pulse - lastFlash) > 0.02f)
            {
                lastFlash = pulse;
                if (block == null) block = new MaterialPropertyBlock();
                glass.GetPropertyBlock(block);
                block.SetFloat("_Flash", pulse * 0.6f);
                glass.SetPropertyBlock(block);
            }
            if (model != null)
            {
                if (!modelCached) { modelHome = model.localScale; modelCached = true; }
                float k = 1f + pulse * 0.08f;
                model.localScale = new Vector3(modelHome.x * k, modelHome.y * k, modelHome.z);
            }
            if (panel == null) return;
            panel.localScale = new Vector3(width, panelHeight * (1f + pulse * 0.1f), panelThickness * (1f + pulse * 3f));
            panel.localPosition = new Vector3(0f, panel.localScale.y * 0.5f, 0f);
        }
    }
}
