using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using OperationHeist.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OperationHeist.Network
{
    [DisallowMultipleComponent, RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class HeistNetworkSession : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        public const ushort DefaultPort = 7777;
        private const string RelayProtocol = "dtls";
        private const string LabScene = "Heist_NetworkLab";
        private static (string Scene, RelayServerData Data)? _incomingRoom;

        [SerializeField] private string defaultAddress = "127.0.0.1";
        [SerializeField] private ushort port = DefaultPort;
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private NetworkDepotMission depot;

        private NetworkManager _manager;
        private UnityTransport _transport;
        private readonly Dictionary<ulong, int> _slots = new();
        private string _coopScene;
        private byte[] _scenePayload;

        public NetworkManager Manager => _manager;
        public NetworkDepotMission Depot => depot;
        public bool IsListening => _manager.IsListening;
        public bool IsHost => _manager.IsHost;
        public bool IsConnecting { get; private set; }
        public string RoomCode { get; private set; }
        public string StatusMessage { get; private set; } = "Crea una sala o únete por código";

        private void Awake()
        {
            _manager = GetComponent<NetworkManager>();
            _transport = GetComponent<UnityTransport>();
            _coopScene = depot != null ? depot.gameObject.scene.name : LabScene;
            _scenePayload = Encoding.UTF8.GetBytes(_coopScene);
            _manager.NetworkConfig.NetworkTransport = _transport;
            _manager.NetworkConfig.PlayerPrefab = playerPrefab;
            _manager.NetworkConfig.ConnectionApproval = true;
            _manager.ConnectionApprovalCallback = ApproveConnection;
            _manager.OnClientConnectedCallback += OnClientConnected;
            _manager.OnClientDisconnectCallback += OnClientDisconnected;
            _manager.OnClientStopped += OnClientStopped;
            _manager.OnServerStopped += OnServerStopped;
        }

        private void Start()
        {
            if (!_incomingRoom.HasValue) return;
            var room = _incomingRoom.Value;
            _incomingRoom = null;
            if (room.Scene != _coopScene) return;
            try
            {
                ConnectToRoom(room.Data);
            }
            catch (Exception exception)
            {
                ReportOnlineError(exception);
            }
        }

        private void OnDestroy()
        {
            if (_manager == null) return;
            _manager.ConnectionApprovalCallback = null;
            _manager.OnClientConnectedCallback -= OnClientConnected;
            _manager.OnClientDisconnectCallback -= OnClientDisconnected;
            _manager.OnClientStopped -= OnClientStopped;
            _manager.OnServerStopped -= OnServerStopped;
        }

        public void Configure(GameObject networkedPlayerPrefab, NetworkDepotMission mission = null)
        {
            playerPrefab = networkedPlayerPrefab;
            depot = mission;
        }

        public async Task CreateOnlineRoomAsync()
        {
            if (!CanConnect) return;
            var contract = CampaignContract.ForScene(_coopScene);
            string prefix = contract == null ? "0" : contract.Number.ToString();
            IsConnecting = true;
            StatusMessage = "Creando sala online…";
            try
            {
                await EnsureOnlineServicesAsync();
                if (this == null) return;
                var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
                if (this == null) return;
                string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if (this == null) return;
                _slots.Clear();
                _manager.NetworkConfig.ConnectionData = _scenePayload;
                _transport.SetRelayServerData(allocation.ToRelayServerData(RelayProtocol));
                if (_manager.StartHost()) RoomCode = prefix + "-" + code;
                else StatusMessage = "No se pudo abrir la sala";
            }
            catch (Exception exception)
            {
                if (this != null) ReportOnlineError(exception);
            }
            finally
            {
                if (this != null) IsConnecting = false;
            }
        }

        public async Task JoinOnlineRoomAsync(string roomCode)
        {
            if (!CanConnect) return;
            if (!TryReadRoomCode(roomCode, out string scene, out string relayCode))
            {
                StatusMessage = "Introduce el código completo, por ejemplo 2-ABC123";
                return;
            }
            if (scene != _coopScene && !Application.CanStreamedLevelBeLoaded(scene))
            {
                StatusMessage = "El contrato de este código no está disponible en esta versión";
                return;
            }

            IsConnecting = true;
            StatusMessage = "Buscando sala online…";
            try
            {
                await EnsureOnlineServicesAsync();
                if (this == null) return;
                var allocation = await RelayService.Instance.JoinAllocationAsync(relayCode);
                if (this == null) return;
                var data = allocation.ToRelayServerData(RelayProtocol);
                if (scene == _coopScene) ConnectToRoom(data);
                else
                {
                    _incomingRoom = (scene, data);
                    SceneManager.LoadSceneAsync(scene);
                    Destroy(gameObject);
                }
            }
            catch (Exception exception)
            {
                _incomingRoom = null;
                if (this != null) ReportOnlineError(exception);
            }
            finally
            {
                if (this != null) IsConnecting = false;
            }
        }

        private bool CanConnect => !IsConnecting && !IsListening && !_manager.ShutdownInProgress;

        private static bool TryReadRoomCode(string roomCode, out string scene, out string relayCode)
        {
            scene = null;
            relayCode = null;
            string code = roomCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code) || code.Length < 3 || code.Length > 24 || code[1] != '-') return false;
            int chapter = code[0] - '0';
            if (chapter < 0 || chapter > CampaignContract.All.Count) return false;
            for (int i = 2; i < code.Length; i++)
                if (!(code[i] >= 'A' && code[i] <= 'Z') && !(code[i] >= '0' && code[i] <= '9')) return false;
            scene = chapter == 0 ? LabScene : CampaignContract.All[chapter - 1].CoopScene;
            relayCode = code.Substring(2);
            return true;
        }

        private static async Task EnsureOnlineServicesAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsAuthorized)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private void ConnectToRoom(RelayServerData data)
        {
            _manager.NetworkConfig.ConnectionData = _scenePayload;
            _transport.SetRelayServerData(data);
            StatusMessage = "Conectando al anfitrión…";
            if (!_manager.StartClient()) StatusMessage = "No se pudo iniciar la conexión";
        }

        private void ReportOnlineError(Exception exception)
        {
            StatusMessage = exception is RelayServiceException relayError
                ? relayError.Reason switch
                {
                    RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.AllocationNotFound or
                        RelayExceptionReason.EntityNotFound or RelayExceptionReason.Gone =>
                        "Código incorrecto o sala cerrada. Pide el código vigente.",
                    RelayExceptionReason.InactiveProject or RelayExceptionReason.Forbidden =>
                        "El servicio de salas no está habilitado para este proyecto.",
                    _ => "No se pudo abrir o encontrar la sala. Inténtalo de nuevo."
                }
                : "No se pudo acceder al servicio online. Revisa tu conexión e inténtalo de nuevo.";
            Debug.LogWarning($"Unity Relay: {exception.GetType().Name}, código {(exception as RequestFailedException)?.ErrorCode}");
        }

        // Direct transport used by local network regression tests.
        public bool StartHost()
        {
            if (!CanConnect) return false;
            _slots.Clear();
            _manager.NetworkConfig.ConnectionData = Array.Empty<byte>();
            _transport.SetConnectionData(defaultAddress, port, defaultAddress);
            bool started = _manager.StartHost();
            if (!started) StatusMessage = "No se pudo iniciar el anfitrión";
            return started;
        }

        public bool StartClient(string address = null, ushort? listenPort = null)
        {
            if (!CanConnect) return false;
            _manager.NetworkConfig.ConnectionData = Array.Empty<byte>();
            string destination = string.IsNullOrWhiteSpace(address) ? defaultAddress : address.Trim();
            ushort destinationPort = listenPort ?? port;
            _transport.SetConnectionData(destination, destinationPort);
            StatusMessage = "Conectando a " + destination + ":" + destinationPort;
            bool started = _manager.StartClient();
            if (!started) StatusMessage = "No se pudo conectar a " + destination;
            return started;
        }

        public void ShutdownSession()
        {
            if (!IsListening || _manager.ShutdownInProgress) return;
            StatusMessage = "Cerrando sesión";
            RoomCode = null;
            _manager.Shutdown();
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            if (request.ClientNetworkId != NetworkManager.ServerClientId && RoomCode != null &&
                (request.Payload == null || !request.Payload.AsSpan().SequenceEqual(_scenePayload)))
            {
                response.Reason = "El código no corresponde a este contrato";
                return;
            }
            if (request.ClientNetworkId != NetworkManager.ServerClientId && depot != null && depot.Phase != MissionPhase.Briefing)
            {
                response.Reason = "La misión ya comenzó";
                return;
            }
            int slot = 0;
            while (slot < MaxPlayers && _slots.ContainsValue(slot)) slot++;
            if (slot == MaxPlayers)
            {
                response.Reason = "Sala llena (máximo 4)";
                return;
            }
            _slots[request.ClientNetworkId] = slot;
            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = depot != null ? depot.SpawnPosition(slot) : new Vector3(-2f + slot * 1.25f, .05f, -4f);
            response.Rotation = Quaternion.identity;
        }

        private void OnClientConnected(ulong clientId)
        {
            StatusMessage = IsHost
                ? "Anfitrión · " + _manager.ConnectedClientsIds.Count + "/" + MaxPlayers + " agentes"
                : "Conectado al anfitrión";
        }

        private void OnClientDisconnected(ulong clientId)
        {
            var spawnManager = _manager.SpawnManager;
            if (_manager.IsServer && clientId != NetworkManager.ServerClientId &&
                spawnManager != null && !_manager.ShutdownInProgress)
            {
                _slots.Remove(clientId);
                foreach (var instance in spawnManager.SpawnedObjectsList)
                {
                    if (instance.TryGetComponent(out NetworkLootItem loot)) loot.RecoverIfCarriedBy(clientId);
                }
                StatusMessage = "Un agente salió de la sesión";
                return;
            }
            if (!IsHost && clientId == _manager.LocalClientId && !_manager.ShutdownInProgress)
                StatusMessage = string.IsNullOrEmpty(_manager.DisconnectReason)
                    ? "Se perdió la conexión con la sala" : _manager.DisconnectReason;
        }

        private void OnClientStopped(bool wasHost)
        {
            if (wasHost) return;
            if (!string.IsNullOrEmpty(_manager.DisconnectReason)) StatusMessage = _manager.DisconnectReason;
            else if (StatusMessage == "Cerrando sesión") StatusMessage = "Sesión cerrada";
            else StatusMessage = "No se pudo conectar o la sala se cerró";
        }

        private void OnServerStopped(bool wasHost)
        {
            RoomCode = null;
            StatusMessage = "Sala cerrada";
        }
    }
}
