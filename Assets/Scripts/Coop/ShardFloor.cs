using UnityEngine;
namespace Spiral.Coop
{
    /// <summary>Mirror-shard floor: sustained running on shards is loud
    /// (alert), crouch-sneaking is quiet. Intro mechanic for Ch3.</summary>
    public class ShardFloor : MonoBehaviour
    {
        public bool NoiseMade { get; private set; }
        public float loudSpeed = 1.4f, sustainSeconds = 0.45f;
        private float _loudTime;
        void OnTriggerStay(Collider other)
        {
            var ctrl = other.GetComponent<Player.WeightedChildController>();
            if (ctrl == null) return;
            if (ctrl.CurrentSpeed > loudSpeed && !ctrl.IsCrouching && ctrl.IsGrounded)
            {
                _loudTime += Time.deltaTime;
                if (_loudTime >= sustainSeconds) NoiseMade = true;
            }
        }
        void Update() { if (_loudTime > 0f) _loudTime = Mathf.Max(0f, _loudTime - Time.deltaTime * 0.5f); }
    }
}
