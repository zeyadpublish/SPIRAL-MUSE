using UnityEngine;

namespace Spiral.Core
{
    /// <summary>Multi-step co-op puzzle; counted by the PlaytimeAuditor.</summary>
    public class CoopPuzzleController : MonoBehaviour
    {
        public string puzzleId;
        [Min(1)] public int steps = 2;
        public bool requiresArcher = true;
        public bool requiresTinkerer = true;
        [Min(0f)] public float estimatedMinutes = 3f;
    }
}
