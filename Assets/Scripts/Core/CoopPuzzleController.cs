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
        public bool solved;
        private void Start()
        {
            var d = SaveSystem.Load();
            if (d != null && d.solvedPuzzles.Contains(
                    string.IsNullOrEmpty(puzzleId) ? name : puzzleId))
                solved = true;
        }
        public void MarkSolved()
        {
            if (solved) return;
            solved = true;
            SaveSystem.RecordUnique(SaveSystem.Current.solvedPuzzles,
                string.IsNullOrEmpty(puzzleId) ? name : puzzleId);
            SaveSystem.RecordProgress("puzzle:solved:" + name);
        }
    }
}
