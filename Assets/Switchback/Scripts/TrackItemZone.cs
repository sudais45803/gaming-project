using UnityEngine;

namespace Switchback
{
    /// <summary>Links an item's 2D trigger back to the visible 3D item.</summary>
    public sealed class TrackItemZone : MonoBehaviour
    {
        public TrackItem Item { get; set; }
    }
}
