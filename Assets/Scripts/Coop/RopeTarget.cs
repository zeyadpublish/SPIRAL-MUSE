using System;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// A rope/chain holding a heavy Sketchfab prop (crate, counterweight).
    /// Archer shoots it: the held prop's Rigidbody unfreezes and drops.
    /// Rope visual is optional (no chain prop in the Core set yet — the
    /// invisible trigger wrapper is the hit volume, per Sketchfab-only).
    /// </summary>
    public class RopeTarget : MonoBehaviour
    {
        [Tooltip("Prop held aloft; needs Rigidbody + Collider.")]
        public Rigidbody heldProp;
        [Tooltip("Optional rope/chain visual, hidden when cut.")]
        public GameObject ropeVisual;

        public bool IsCut { get; private set; }
        public event Action OnCut;

        private void Awake()
        {
            if (heldProp != null) heldProp.isKinematic = true;
        }

        public void Cut()
        {
            if (IsCut) return;
            IsCut = true;
            if (ropeVisual != null) ropeVisual.SetActive(false);
            if (heldProp != null)
            {
                heldProp.isKinematic = false;
                heldProp.WakeUp();
            }
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            OnCut?.Invoke();
            Spiral.Core.SaveSystem.RecordUnique(Spiral.Core.SaveSystem.Current.solvedPuzzles, name);
            Spiral.Core.SaveSystem.RecordProgress("puzzle:rope-cut:"+name);
        }
    }
}
