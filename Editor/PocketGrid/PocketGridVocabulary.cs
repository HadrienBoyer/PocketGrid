#if UNITY_EDITOR
using TappyTale.GameEditor.Data;
using UnityEngine;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// Beginner-friendly UI vocabulary for PocketGrid.
    /// Keeps 100% compatibility with underlying HotspotDefinition assets while presenting
    /// universal "Block" terminology to junior Unity developers.
    /// </summary>
    public static class PocketGridVocabulary
    {
        public const string ProductName = "PocketGrid";
        public const string ProductTagline = "POCKETGRID LITE  ·  2D & 3D GRID MAKER";
        public const string BlockSingular = "Block";
        public const string BlockPlural = "Blocks";

        public static string KindLabel(HotspotKind kind) => kind switch
        {
            HotspotKind.Player => "Hero",
            HotspotKind.Enemy => "Enemy",
            HotspotKind.Boss => "Boss",
            HotspotKind.Obstacle => "Wall / Prop",
            HotspotKind.Pickable => "Loot & Key",
            HotspotKind.Interactable => "Chest / Door",
            HotspotKind.Trigger => "Portal / Event",
            _ => "Block"
        };

        public static string KindBadge(HotspotKind kind) => kind switch
        {
            HotspotKind.Player => "PLAYER SPAWN",
            HotspotKind.Enemy => "HAZARD",
            HotspotKind.Boss => "BOSS",
            HotspotKind.Obstacle => "SOLID WALL",
            HotspotKind.Pickable => "COLLECTIBLE",
            HotspotKind.Interactable => "INTERACTABLE",
            HotspotKind.Trigger => "GOAL / TRIGGER",
            _ => "BLOCK"
        };

        public static string KindCategory(HotspotKind kind) => kind switch
        {
            HotspotKind.Player or HotspotKind.Enemy or HotspotKind.Boss => "Characters",
            HotspotKind.Obstacle => "Walls & Props",
            HotspotKind.Pickable => "Loot & Keys",
            _ => "Doors & Portals"
        };

        public static Color KindAccent(HotspotKind kind) => kind switch
        {
            HotspotKind.Player => new Color(0.24f, 0.68f, 1.00f),
            HotspotKind.Enemy => new Color(0.95f, 0.30f, 0.34f),
            HotspotKind.Boss => new Color(0.75f, 0.32f, 0.94f),
            HotspotKind.Obstacle => new Color(0.56f, 0.62f, 0.68f),
            HotspotKind.Pickable => new Color(0.28f, 0.86f, 0.50f),
            HotspotKind.Interactable => new Color(1.00f, 0.72f, 0.22f),
            HotspotKind.Trigger => new Color(0.24f, 0.88f, 0.96f),
            _ => new Color(0.85f, 0.85f, 0.85f)
        };
    }
}
#endif
