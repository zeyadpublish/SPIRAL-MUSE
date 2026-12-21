using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Chase sequence; counted by the PlaytimeAuditor.</summary>
    public class ChaseSequenceController : MonoBehaviour
    {
        public string chaseId;
        [Min(0f)] public float estimatedMinutes = 1.5f;
    }
}
