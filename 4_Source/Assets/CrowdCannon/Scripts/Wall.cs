using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// A solid block units can't pass, such as the wall that splits the track into lanes. Its footprint
    /// is the object's position and scale on the ground (X and Z), so move and scale the cube in the
    /// scene to reshape it. Keep it unrotated.
    /// </summary>
    public class Wall : MonoBehaviour
    {
        [Tooltip("Units that hit the end of this wall head-on are nudged sideways so they don't get stuck.")]
        public bool slideAroundEnds = true;
        [Tooltip("Which way units slide off the wall's ends: 0 = towards the nearer side, -1 = always left, 1 = always right. Use it for walls that touch the track edge.")]
        public int slideBias;

        public float MinX { get { return transform.position.x - transform.lossyScale.x * 0.5f; } }
        public float MaxX { get { return transform.position.x + transform.lossyScale.x * 0.5f; } }
        public float MinZ { get { return transform.position.z - transform.lossyScale.z * 0.5f; } }
        public float MaxZ { get { return transform.position.z + transform.lossyScale.z * 0.5f; } }
    }
}
