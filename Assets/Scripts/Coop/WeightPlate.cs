using System.Collections.Generic;
using Spiral.Player;
using UnityEngine;

namespace Spiral.Coop
{
    /// <summary>
    /// Early weight puzzle (LN3 grammar): combined body mass is the tool.
    /// One child alone only sinks the plate a little (visibly insufficient);
    /// BOTH children standing on it sink it fully and lower/open the target
    /// (gate, drawbridge, platform). Releasing either child lets it rise.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WeightPlate : MonoBehaviour
    {
        public Transform target;                 // gate/platform that moves
        public Vector3 targetOffset = new Vector3(0f, -2.2f, 0f);
        public float sinkSolo = 0.04f;
        public float sinkBoth = 0.14f;
        public float moveSpeed = 0.8f;

        public int KidsOnPlate => _kids.Count;
        public bool FullyPressed => _kids.Count >= 2;
        public float PressAmount { get; private set; }

        private readonly HashSet<WeightedChildController> _kids = new();
        private Vector3 _plateHome, _targetHome;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            _plateHome = transform.position;
            if (target != null) _targetHome = target.position;
        }

        private void OnTriggerEnter(Collider other)
        {
            var k = other.GetComponentInParent<WeightedChildController>();
            if (k != null) _kids.Add(k);
        }

        private void OnTriggerExit(Collider other)
        {
            var k = other.GetComponentInParent<WeightedChildController>();
            if (k != null) _kids.Remove(k);
        }

        private void Update()
        {
            float goal = FullyPressed ? 1f : _kids.Count == 1 ? 0.28f : 0f;
            PressAmount = Mathf.MoveTowards(PressAmount, goal, moveSpeed * Time.deltaTime);
            float sink = Mathf.Lerp(0f, sinkBoth, PressAmount);
            if (_kids.Count == 1 && PressAmount < 0.28f) sink = sinkSolo * (PressAmount / 0.28f);
            transform.position = _plateHome + Vector3.down * sink;
            if (target != null)
                target.position = Vector3.Lerp(_targetHome, _targetHome + targetOffset,
                    Mathf.SmoothStep(0f, 1f, PressAmount));
        }
    }
}
