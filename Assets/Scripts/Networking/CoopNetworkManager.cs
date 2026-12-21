using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Spiral.Networking
{
    public enum KidRole { Archer = 0, Tinkerer = 1 }

    /// <summary>
    /// SPIRAL co-op session manager (Phase 1e).
    /// Localhost/LAN direct-IP works today (host + client). Relay/Lobby
    /// online path is implemented but requires the Unity project to be
    /// linked to a Unity Services (cloud) project in the dashboard;
    /// until Sebastian links it, online calls fail gracefully with a
    /// clear status instead of crashing.
    /// Role assignment AUTOMATIC (Zeyad): host = character with MOST
    /// missions = Ren/Tinkerer (valve/fuse/winch/lever), guest = Mira/
    /// Archer (fewer but distinct high-quality bow-rope/zipline/stealth
    /// missions). See MULTIPLAYER_MISSIONS.md audit.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public class CoopNetworkManager : MonoBehaviour
    {
        public static CoopNetworkManager Instance { get; private set; }

        [Header("Player prefabs (NetworkObject + NetworkTransform owner-auth)")]
        public GameObject archerPrefab;
        public GameObject tinkererPrefab;
        public Transform archerSpawn;
        public Transform tinkererSpawn;

        [Header("Direct connection")]
        public string defaultAddress = "127.0.0.1";
        public ushort defaultPort = 7777;

        public string Status { get; private set; } = "offline";
        public string LobbyCode { get; private set; }
        public event Action<string> OnStatusChanged;

        private NetworkManager _nm;
        private UnityTransport _transport;
        private Lobby _lobby;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _nm = GetComponent<NetworkManager>();
            _transport = GetComponent<UnityTransport>();
            if (_transport == null) _transport = gameObject.AddComponent<UnityTransport>();
            _nm.NetworkConfig.NetworkTransport = _transport;
            _nm.NetworkConfig.ConnectionApproval = true;
            _nm.ConnectionApprovalCallback = ApproveConnection;
            _nm.OnClientConnectedCallback += OnClientConnected;
            _nm.OnClientDisconnectCallback += id =>
                SetStatus($"client {id} disconnected");
        }

        private void SetStatus(string s)
        {
            Status = s;
            Debug.Log("[CoopNet] " + s);
            OnStatusChanged?.Invoke(s);
        }

        // ---------- Direct IP / localhost (tested path) ----------

        public bool StartHostLocal(ushort port = 0)
        {
            _transport.SetConnectionData("0.0.0.0",
                port == 0 ? defaultPort : port, "0.0.0.0");
            bool ok = _nm.StartHost();
            SetStatus(ok ? $"hosting (Ren, most missions) on port {_transport.ConnectionData.Port}"
                         : "host start FAILED");
            return ok;
        }

        public bool StartClientLocal(string address = null, ushort port = 0,
            KidRole role = KidRole.Archer)
        {
            _transport.SetConnectionData(
                string.IsNullOrEmpty(address) ? defaultAddress : address,
                port == 0 ? defaultPort : port);
            _nm.NetworkConfig.ConnectionData = new[] { (byte)role };
            bool ok = _nm.StartClient();
            SetStatus(ok ? $"client connecting as {role} to " +
                           $"{_transport.ConnectionData.Address}:{_transport.ConnectionData.Port}"
                         : "client start FAILED");
            return ok;
        }

        public void Shutdown()
        {
            if (_nm != null && _nm.IsListening) _nm.Shutdown();
            SetStatus("offline");
        }

        // ---------- Connection approval + role spawn ----------

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest req,
            NetworkManager.ConnectionApprovalResponse res)
        {
            res.Approved = true;
            res.CreatePlayerObject = false; // we spawn role prefab ourselves
            res.Pending = false;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!_nm.IsServer) return;
            bool isHost = clientId == _nm.LocalClientId;
            var role = isHost ? KidRole.Tinkerer : KidRole.Archer; // host=Ren most missions, guest=Mira
            var prefab = role == KidRole.Archer ? archerPrefab : tinkererPrefab;
            var spawn = role == KidRole.Archer ? archerSpawn : tinkererSpawn;
            if (prefab == null)
            {
                Debug.LogError($"[CoopNet] No prefab for {role}");
                return;
            }
            var go = Instantiate(prefab,
                spawn != null ? spawn.position : Vector3.zero,
                spawn != null ? spawn.rotation : Quaternion.identity);
            go.name = role.ToString() + (isHost ? " (Host)" : " (Client)");
            var netObj = go.GetComponent<NetworkObject>();
            netObj.SpawnAsPlayerObject(clientId, destroyWithScene: false);
            SetStatus($"spawned {role} for client {clientId}");
        }

        // ---------- Unity Services: Relay + Lobby (needs cloud link) ----------

        public bool ServicesLinked =>
            !string.IsNullOrEmpty(Application.cloudProjectId);

        private async Task<bool> EnsureServicesAsync()
        {
            if (!ServicesLinked)
            {
                SetStatus("online unavailable: project not linked to Unity " +
                          "Services (dashboard step required) — use direct IP");
                return false;
            }
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (Exception e)
            {
                SetStatus("Unity Services init failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Host online via Relay, publish join code in a Lobby.</summary>
        public async Task<bool> StartHostOnlineAsync()
        {
            if (!await EnsureServicesAsync()) return false;
            try
            {
                Allocation alloc = await RelayService.Instance
                    .CreateAllocationAsync(1);
                string joinCode = await RelayService.Instance
                    .GetJoinCodeAsync(alloc.AllocationId);
                var ep = alloc.ServerEndpoints.Find(e => e.ConnectionType == "dtls")
                    ?? alloc.ServerEndpoints[0];
                _transport.SetHostRelayData(ep.Host, (ushort)ep.Port,
                    alloc.AllocationIdBytes, alloc.Key, alloc.ConnectionData,
                    ep.Secure);
                _lobby = await LobbyService.Instance.CreateLobbyAsync(
                    "SPIRAL", 2, new CreateLobbyOptions
                    {
                        IsPrivate = true,
                        Data = new System.Collections.Generic.Dictionary<string, DataObject>
                        {
                            ["joinCode"] = new DataObject(
                                DataObject.VisibilityOptions.Member, joinCode)
                        }
                    });
                LobbyCode = _lobby.LobbyCode;
                bool ok = _nm.StartHost();
                SetStatus(ok ? $"online host, lobby code {LobbyCode}"
                             : "online host start FAILED");
                return ok;
            }
            catch (Exception e)
            {
                SetStatus("online host failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Join online by Lobby code -> Relay allocation.</summary>
        public async Task<bool> StartClientOnlineAsync(string lobbyCode)
        {
            if (!await EnsureServicesAsync()) return false;
            try
            {
                _lobby = await LobbyService.Instance
                    .JoinLobbyByCodeAsync(lobbyCode);
                string joinCode = _lobby.Data["joinCode"].Value;
                JoinAllocation join = await RelayService.Instance
                    .JoinAllocationAsync(joinCode);
                var ep = join.ServerEndpoints.Find(e => e.ConnectionType == "dtls")
                    ?? join.ServerEndpoints[0];
                _transport.SetClientRelayData(ep.Host, (ushort)ep.Port,
                    join.AllocationIdBytes, join.Key, join.ConnectionData,
                    join.HostConnectionData, ep.Secure);
                _nm.NetworkConfig.ConnectionData =
                    new[] { (byte)KidRole.Archer };
                bool ok = _nm.StartClient();
                SetStatus(ok ? "online client connecting as Mira (guest)" : "online client FAILED");
                return ok;
            }
            catch (Exception e)
            {
                SetStatus("online join failed: " + e.Message);
                return false;
            }
        }
    }
}
