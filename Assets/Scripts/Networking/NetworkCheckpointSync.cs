using Unity.Netcode;
using UnityEngine;

namespace Spiral.Networking
{
    /// <summary>
    /// Server-authoritative checkpoint state shared by both peers.
    /// Host activates; clients observe via NetworkVariable.
    /// </summary>
    public class NetworkCheckpointSync : NetworkBehaviour
    {
        private readonly NetworkVariable<Unity.Collections.FixedString64Bytes> _checkpointId = new(
            default, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public string CheckpointId => _checkpointId.Value.ToString();

        public void ServerSetCheckpoint(string id)
        {
            Debug.Log($"[CoopNet] ServerSetCheckpoint {id} IsServer={IsServer} IsSpawned={IsSpawned} go={name}");
            if (IsServer) _checkpointId.Value = new Unity.Collections.FixedString64Bytes(id);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCheckpointServerRpc(string id)
        {
            ServerSetCheckpoint(id);
            Debug.Log($"[CoopNet] checkpoint synced: {id}");
        }
    }

}
