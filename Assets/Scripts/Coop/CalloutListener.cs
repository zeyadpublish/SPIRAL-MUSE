using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>Records heard callouts; base for AI companion / enemies.</summary>
    public class CalloutListener : MonoBehaviour, ICalloutListener
    {
        public static readonly List<CalloutListener> Registry =
            new List<CalloutListener>();

        private void OnEnable() { if (!Registry.Contains(this)) Registry.Add(this); }
        private void OnDisable() => Registry.Remove(this);

        public int HeardCount { get; private set; }
        public Vector3 LastOrigin { get; private set; }
        public event Action<Vector3> OnHeard;

        public void OnCalloutHeard(Vector3 origin, float radius, GameObject caller)
        {
            HeardCount++;
            LastOrigin = origin;
            OnHeard?.Invoke(origin);
        }
    }

}
