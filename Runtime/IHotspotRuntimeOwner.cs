using PocketGrid.Data;
using UnityEngine;

namespace PocketGrid.Runtime
{
    public interface IHotspotRuntimeOwner
    {
        bool TryActivateHotspot(HotspotRuntimeBinding binding);
        void NotifyHotspotDefeated(HotspotRuntimeBinding binding);
    }
}
