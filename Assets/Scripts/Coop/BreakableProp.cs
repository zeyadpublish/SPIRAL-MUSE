using System;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Cracked wall / padlock / rotten crate the Tinkerer's wrench breaks.
    /// Intact Sketchfab visual swaps to debris Sketchfab props; collider
    /// wrapper disables so the path opens. Noise hook for stealth later.
    /// </summary>
    public class BreakableProp : MonoBehaviour
    {
        public GameObject intactVisual;
        public GameObject[] debrisVisuals;
        [Tooltip("Stealth noise radius emitted on break (metres).")]
        public float noiseRadius = 6f;

        public bool IsBroken { get; private set; }
        public event Action OnBroken;

        private void Awake()
        {
            if (debrisVisuals != null)
                foreach (var d in debrisVisuals)
                    if (d != null) d.SetActive(false);
        }

        public void Break()
        {
            if (IsBroken) return;
            IsBroken = true;
            Spiral.Core.SaveSystem.RecordUnique(Spiral.Core.SaveSystem.Current.solvedPuzzles, name);
            Spiral.Core.SaveSystem.RecordProgress("puzzle:break:"+name);
            if (intactVisual != null) intactVisual.SetActive(false);
            if (debrisVisuals != null)
                foreach (var d in debrisVisuals)
                    if (d != null) d.SetActive(true);
            foreach (var col in GetComponentsInChildren<Collider>(true))
                col.enabled = false;
            OnBroken?.Invoke();
        }
    }
}
