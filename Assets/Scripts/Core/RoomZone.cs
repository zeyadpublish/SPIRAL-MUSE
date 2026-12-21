using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Marks one unique room/zone for the PlaytimeAuditor quota count.</summary>
    public class RoomZone : MonoBehaviour
    {
        public string roomId;
        public string displayName;
        [Range(1, 6)] public int chapter = 1;
        [Range(1, 4)] public int act = 1;
    }
}
