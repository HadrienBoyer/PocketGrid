using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketGrid.Data
{
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/PlayerDefinition.png")]
    [CreateAssetMenu(menuName = "PocketGrid/Player")]
    public sealed class PlayerDefinition : HotspotDefinition
    {
        public override HotspotKind Kind => HotspotKind.Player;
        public int maxHealth = 5;
        public float moveSpeed = 5f;
        public int attackDamage = 1;
    }
}
