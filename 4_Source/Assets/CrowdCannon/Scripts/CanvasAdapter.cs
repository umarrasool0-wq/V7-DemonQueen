using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// Keeps the UI inside the screen in portrait, landscape and tablet sizes: matches width on
    /// screens taller than the reference resolution and height on everything wider.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class CanvasAdapter : MonoBehaviour
    {
        CanvasScaler scaler;
        int lastW;
        int lastH;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) Apply();
        }

        void Apply()
        {
            lastW = Screen.width;
            lastH = Screen.height;
            if (scaler == null || lastH <= 0) return;
            Vector2 r = scaler.referenceResolution;
            float refAspect = r.x / r.y;
            float aspect = (float)lastW / lastH;
            scaler.matchWidthOrHeight = aspect < refAspect ? 0f : 1f;
        }
    }
}
