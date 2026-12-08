using System;
using System.Collections.Generic;
using UnityEngine;

namespace TappyTale.GameEditor.Data
{
    public abstract class HotspotDefinition : IdentifiedAsset
    {
        public string displayName = "New Hotspot";
        [TextArea(2, 5)] public string description;
        public Color editorColor = Color.white;
        public Texture2D icon;
        public GameObject prefab;
        public Vector3 worldOffset;
        [Header("2D Presentation (Optional)")]
        [Tooltip("Optional 2D top-down prefab used when GameManager runs in TopDown2D mode on the same grid.")]
        public GameObject prefab2D;
        public Vector3 worldOffset2D;
        public bool spawnAtRuntime = true;
        public abstract HotspotKind Kind { get; }

        public GameObject ResolvePrefab(PresentationMode mode)
        {
            if (mode == PresentationMode.TopDown2D && prefab2D != null)
                return prefab2D;
            return prefab;
        }

        public Vector3 ResolveOffset(PresentationMode mode)
        {
            if (mode == PresentationMode.TopDown2D && prefab2D != null)
                return worldOffset2D;
            return worldOffset;
        }
    }
}
