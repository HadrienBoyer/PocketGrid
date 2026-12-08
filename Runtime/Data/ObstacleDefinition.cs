using UnityEngine;

namespace TappyTale.GameEditor.Data
{
    /// <summary>
    /// Grid-authored solid wall, pillar, torch, or decorative prop block.
    /// </summary>
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/World.png")]
    [CreateAssetMenu(menuName = "Tappy Tale/Game Editor/Wall or Obstacle")]
    public sealed class ObstacleDefinition : HotspotDefinition
    {
        public override HotspotKind Kind => HotspotKind.Obstacle;

        [Tooltip("Blocks player and enemy movement.")]
        public bool isSolid = true;

        [Tooltip("Decorative props (e.g. torches, statues) can still be solid or walkable.")]
        public bool isDecorative;
    }
}
