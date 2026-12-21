using Spiral.Player;
using Unity.Netcode;
using UnityEngine;

namespace Spiral.Networking
{
    /// <summary>
    /// Per-player network glue (Phase 1e). Movement transform sync is
    /// handled by NetworkTransform (owner authority) on the prefab;
    /// this component gates local input to the owner, mirrors animator
    /// speed/crouch to remotes, and routes tool actions through RPCs
    /// so both peers see bow/wrench/callout/boost events.
    /// Solo/offline: no NetworkManager listening -> behaves as local.
    /// </summary>
    [RequireComponent(typeof(WeightedChildController))]
    public class NetworkPlayerSync : NetworkBehaviour
    {
        public KidRole role;
        public WeightedChildController controller;
        public Animator animator;

        private readonly NetworkVariable<float> _netSpeed = new(
            0f, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _netCrouch = new(
            false, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        public int RemoteToolEvents { get; private set; }
        public string LastRemoteToolEvent { get; private set; } = "";

        private bool Offline => NetworkManager == null || !IsSpawned;

        private void Awake()
        {
            if (controller == null)
                controller = GetComponent<WeightedChildController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);
        }

        public override void OnNetworkSpawn()
        {
            bool mine = IsOwner;
            if (controller != null) controller.enabled = mine;
            Debug.Log($"[CoopNet] {role} spawned owner={OwnerClientId} " +
                      $"mine={mine} pos={transform.position}");
        }

        private void Update()
        {
            if (Offline || controller == null) return;
            if (IsOwner)
            {
                _netSpeed.Value = controller.CurrentSpeed;
                _netCrouch.Value = controller.IsCrouching;
            }
            else if (animator != null)
            {
                animator.SetFloat("Speed", _netSpeed.Value);
                animator.SetBool("Crouch", _netCrouch.Value);
            }
        }

        // ---------- Tool RPC stubs (owner -> server -> all) ----------

        public void RequestToolAction(string action, Vector3 origin,
            Vector3 direction)
        {
            if (Offline) { ApplyToolAction(action, origin, direction); return; }
            ToolActionServerRpc(action, origin, direction);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ToolActionServerRpc(string action, Vector3 origin,
            Vector3 direction)
        {
            // Server validates role/tool pairing, then broadcasts.
            ToolActionClientRpc(action, origin, direction);
        }

        [Rpc(SendTo.Everyone)]
        private void ToolActionClientRpc(string action, Vector3 origin,
            Vector3 direction)
        {
            ApplyToolAction(action, origin, direction);
        }

        private void ApplyToolAction(string action, Vector3 origin,
            Vector3 direction)
        {
            RemoteToolEvents++;
            LastRemoteToolEvent = action;
            Debug.Log($"[CoopNet] tool event '{action}' by {role} " +
                      $"at {origin} dir {direction}");
            if (controller != null)
            {
                string trigger = action switch
                {
                    "bow" => "BowShoot",
                    "wrench" => "Melee",
                    "throw" => "Throw",
                    _ => null
                };
                if (trigger != null) controller.PlayAction(trigger);
            }
            // callout / boost gameplay effects hook in here per chapter:
            // Callout.Ping() on the owning kid, CoopBoost launch partner.
        }
    }
}
