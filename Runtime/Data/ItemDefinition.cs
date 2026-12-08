using UnityEngine;

namespace TappyTale.GameEditor.Data
{
    public enum ItemKind
    {
        Health,
        Currency,
        Key,
        Custom
    }

    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/ItemDefinition.png")]
    [CreateAssetMenu(menuName = "PocketGrid/Item")]
    public sealed class ItemDefinition : IdentifiedAsset
    {
        public string displayName = "New Item";
        [TextArea] public string description;
        public ItemKind kind;
        public Texture2D icon;
    }
}
