using UnityEngine;

namespace CrowdCannon
{
    /// <summary>
    /// One level (stage) and its pieces, under one root object: gates, walls, push barriers, tunnels,
    /// crates, swinging bars and the enemy tower.
    /// CrowdGame turns on one level root at a time. To make a new level, duplicate a level root,
    /// rearrange its pieces, and add it to CrowdGame's Levels list (and refresh the lists here with
    /// the component's "Collect Children" context menu).
    /// </summary>
    public class Level : MonoBehaviour
    {
        [Tooltip("Round name, shown at the top (\"LEVEL 1\").")]
        public string title = "LEVEL 1";
        public Gate[] gates;
        public Wall[] walls;
        public PushBarrier[] barriers;
        public Tunnel[] tunnels;
        public Crate[] crates;
        public Sweeper[] sweepers;
        public EnemyTower tower;
        [Tooltip("The white line the cannon sits on. It belongs to this round's stretch of bridge, so it rolls away with it between rounds.")]
        public GameObject rail;

        UnityEngine.UI.Graphic[] labels;

        /// <summary>
        /// The current round's numbers and signs are drawn on top of everything (never hidden); a round
        /// further up the bridge keeps normal depth, so its small far labels don't pile up on screen.
        /// </summary>
        public void SetLabelsOnTop(Material overlay, bool onTop)
        {
            if (overlay == null) return;
            if (labels == null)
            {
                System.Collections.Generic.List<UnityEngine.UI.Graphic> list = new System.Collections.Generic.List<UnityEngine.UI.Graphic>();
                foreach (Canvas c in GetComponentsInChildren<Canvas>(true))
                    if (c.renderMode == RenderMode.WorldSpace) list.AddRange(c.GetComponentsInChildren<UnityEngine.UI.Graphic>(true));
                labels = list.ToArray();
            }
            for (int i = 0; i < labels.Length; i++) if (labels[i] != null) labels[i].material = onTop ? overlay : null;
        }

        [ContextMenu("Collect Children")]
        public void CollectChildren()
        {
            gates = GetComponentsInChildren<Gate>(true);
            walls = GetComponentsInChildren<Wall>(true);
            barriers = GetComponentsInChildren<PushBarrier>(true);
            tunnels = GetComponentsInChildren<Tunnel>(true);
            crates = GetComponentsInChildren<Crate>(true);
            sweepers = GetComponentsInChildren<Sweeper>(true);
            tower = GetComponentInChildren<EnemyTower>(true);
        }
    }
}
