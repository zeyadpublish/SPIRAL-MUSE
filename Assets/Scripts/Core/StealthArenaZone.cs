using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Stealth arena volume; counted by the PlaytimeAuditor.</summary>
    public class StealthArenaZone : MonoBehaviour
    {
        public string arenaId;
        [Min(0f)] public float estimatedMinutes = 2f;
    }
}
