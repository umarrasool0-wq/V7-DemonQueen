using UnityEngine;

namespace CrowdCannon
{
    /// <summary>Keeps a world-space label turned to the camera.</summary>
    public class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            Camera c = Camera.main;
            if (c != null) transform.rotation = c.transform.rotation;
        }
    }
}
