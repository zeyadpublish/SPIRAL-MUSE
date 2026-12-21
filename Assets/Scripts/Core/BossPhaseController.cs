using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Boss encounter; auditor requires exactly 1 per chapter with >= 3 phases.</summary>
    public class BossPhaseController : MonoBehaviour
    {
        public string bossName;
        [Min(1)] public int phaseCount = 3;
        [Min(0f)] public float estimatedMinutes = 6f;
    }
}
