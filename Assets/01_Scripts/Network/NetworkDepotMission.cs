using System;
using OperationHeist.Player;
using Unity.Netcode;
using UnityEngine;

namespace OperationHeist.Network
{
    [DisallowMultipleComponent, RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkDepotMission : NetworkBehaviour
    {
        [ClientRpc]
        public void ContinueClientRpc(string roomCode, bool campaign)
        {
            if (!IsHost) NetworkManager.GetComponent<HeistNetworkSession>().FollowHost(roomCode, campaign);
        }

        private const ulong NoVaultRequester = ulong.MaxValue;
        private const float VaultConfirmationSeconds = 10f;
        [SerializeField] private NetworkLootItem[] dossiers;
        [SerializeField] private Collider terminal;
        [SerializeField] private Renderer extractionZone;
        [SerializeField] private PatrolGuard guard;
        [SerializeField] private PatrolGuard innerGuard;
        [SerializeField] private Vector3 spawnPoint;
        [SerializeField] private float duration = 300f;
        [SerializeField] private BankSecurity bankSecurity;
        [SerializeField] private BankSecuritySwitch[] bankSwitches;
        [SerializeField] private BankVaultAccess bankVault;
        [SerializeField] private MissionControl[] controls;

        private readonly NetworkVariable<MissionPhase> _phase = new(MissionPhase.Briefing);
        private readonly NetworkVariable<int> _deposited = new();
        private readonly NetworkVariable<CampaignPayout> _payout = new();
        private Guid _campaignAttempt;
        private int _peakAlarm;
        private readonly NetworkVariable<int> _seconds = new(300);
        private readonly NetworkVariable<int> _alarmPercent = new();
        private readonly NetworkVariable<int> _wires = new();
        private readonly NetworkVariable<int> _breakers = new();
        private readonly NetworkVariable<int> _controlProgress = new();
        private readonly NetworkVariable<bool> _intelRecovered = new();
        private ContractIntel _intel;
        public bool IntelRecovered => _intelRecovered.Value;
        private NetworkList<ulong> _readyAgents;
        private readonly System.Collections.Generic.HashSet<ulong> _settledGuests = new();

        public bool WaitingForProfiles => IsHost && Payout.Available &&
            _settledGuests.Count + 1 < NetworkManager.ConnectedClientsIds.Count;

        [ServerRpc(RequireOwnership = false)]
        public void ConfirmResultServerRpc(ServerRpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (Phase == MissionPhase.Won && Payout.Available && sender != NetworkManager.ServerClientId &&
                NetworkManager.ConnectedClients.ContainsKey(sender))
                _settledGuests.Add(sender);
        }
        private readonly NetworkVariable<bool> _vaultOpen = new();
        private readonly NetworkVariable<ulong> _vaultRequester = new(NoVaultRequester);
        private float _vaultConfirmBy;
        private float _remaining;
        private MissionAlarm _alarm = new();
        private readonly NetworkVariable<int> _alarmLevel = new();
        private readonly NetworkVariable<int> _emergency = new();
        private readonly NetworkVariable<GuardState> _guardState = new();
        private readonly NetworkVariable<float> _suspicion = new();
        private readonly NetworkVariable<bool> _spotted = new();
        private readonly NetworkVariable<int> _failure = new();
        private readonly NetworkVariable<float> _guardStun = new();
        private readonly NetworkVariable<GuardSnapshot> _reinforcementOne = new();
        private readonly NetworkVariable<GuardSnapshot> _reinforcementTwo = new();
        private readonly NetworkVariable<GuardSnapshot> _innerGuardSnapshot = new();
        private GuardNavigation _navigation;
        private UnityEngine.SceneManagement.Scene _levelScene;
        public GuardNavigation Navigation => _navigation;
        private GuardReinforcements _reinforcements;
        public int ReinforcementCount => _reinforcements?.ActiveCount ?? 0;
        public PatrolGuard GetGuard(int id) => id == 0 ? guard :
            id == GuardReinforcements.Capacity + 1 ? innerGuard : _reinforcements?.Get(id - 1);
        public int GuardId(PatrolGuard target)
        {
            if (target == null) return -1;
            for (int i = 0; i <= GuardReinforcements.Capacity + 1; i++) if (GetGuard(i) == target) return i;
            return -1;
        }
        public int AlarmLevel => _alarmLevel.Value;
        public int EmergencyRemaining => _emergency.Value;
        public string FailureReason => _failure.Value == 1 ? "Tiempo agotado" :
            _failure.Value == 2 ? "Evacuación de emergencia agotada" : "Equipo fuera de combate";
        private Vector3 _guardPosition;
        private Quaternion _guardRotation;
        private Vector3 _innerGuardPosition;
        private Quaternion _innerGuardRotation;

        public MissionPhase Phase => _phase.Value;
        public CampaignPayout Payout => _payout.Value;
        public int Deposited => _deposited.Value;
        public int Required => dossiers.Length;
        public int Seconds => _seconds.Value;
        public int AlarmPercent => _alarmPercent.Value;
        public Collider Terminal => terminal;
        public bool IsBank => bankSecurity != null;
        public int ReadyAgents => _readyAgents.Count + 1;
        public bool IsReady(ulong playerId) => playerId == NetworkManager.ServerClientId || _readyAgents.Contains(playerId);
        public string CurrentInstruction => controls != null && _controlProgress.Value < controls.Length
            ? controls[_controlProgress.Value].Action : null;
        public bool VaultAvailable => !IsBank || _vaultOpen.Value;
        public bool AccessGranted => IsBank && bankSecurity.AccessGranted;
        public bool CamerasOffline => IsBank && bankSecurity.CamerasOffline;
        public bool VaultAwaitingPartner => _vaultRequester.Value != NoVaultRequester;
        public string BankPrompt(BankSecuritySwitch control) => bankSecurity.Prompt(control.Channel);
        public string BankVaultPrompt(ulong agentId) => !VaultAwaitingPartner ? bankVault.Prompt :
            _vaultRequester.Value == agentId ? "Otro agente debe confirmar la apertura" : "[E] Confirma la apertura";

        public void ConfigureBank(BankSecurity security, BankSecuritySwitch[] switches, BankVaultAccess vault)
        {
            bankSecurity = security;
            bankSwitches = switches;
            bankVault = vault;
            duration = 240f;
        }

        public void Configure(NetworkLootItem[] items, Collider extractionTerminal, Renderer zone,
            PatrolGuard patrol, Vector3 playerSpawn, float seconds = 300f, MissionControl[] sequence = null,
            PatrolGuard interior = null)
        {
            dossiers = items;
            terminal = extractionTerminal;
            extractionZone = zone;
            guard = patrol;
            spawnPoint = playerSpawn;
            duration = seconds;
            controls = sequence;
            innerGuard = interior;
        }

        private void Awake()
        {
            _readyAgents = new NetworkList<ulong>();
            _levelScene = gameObject.scene;
            _intel = CampaignAnnex.Install(_levelScene, controls);
            _guardPosition = guard.transform.position;
            _guardRotation = guard.transform.rotation;
            if (innerGuard != null)
            {
                _innerGuardPosition = innerGuard.transform.position;
                _innerGuardRotation = innerGuard.transform.rotation;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _readyAgents.Clear();
                _settledGuests.Clear();
                NetworkManager.OnClientDisconnectCallback += RemoveReadyAgent;
                var ignored = System.Array.ConvertAll(dossiers, item => item.transform);
                _navigation = new GuardNavigation(_levelScene, guard.transform.position, ignored);
                guard.SetNavigation(_navigation);
                if (innerGuard != null) innerGuard.SetNavigation(_navigation);
            }
            _reinforcements?.Dispose();
            _reinforcements = new GuardReinforcements(guard, _navigation, transform);
            _reinforcements.Reset();
            _intelRecovered.OnValueChanged += ApplyIntel;
            if (IsServer) _intelRecovered.Value = false;
            ApplyIntel(false, _intelRecovered.Value);
            _controlProgress.OnValueChanged += ApplyControls;
            if (IsServer) _controlProgress.Value = 0;
            ApplyControls(0, _controlProgress.Value);
            if (IsBank)
            {
                _wires.OnValueChanged += ApplySecurity;
                _breakers.OnValueChanged += ApplySecurity;
                _vaultOpen.OnValueChanged += ApplyVault;
                if (IsServer)
                {
                    _wires.Value = 0;
                    _breakers.Value = 0;
                    _vaultOpen.Value = false;
                    _vaultRequester.Value = NoVaultRequester;
                }
                ApplySecurity(0, 0);
                ApplyVault(false, _vaultOpen.Value);
            }
            if (!IsServer) return;
            _campaignAttempt = Guid.Empty;
            _peakAlarm = 0;
            _payout.Value = default;
            _phase.Value = MissionPhase.Briefing;
            _deposited.Value = 0;
            _remaining = duration;
            _seconds.Value = Mathf.CeilToInt(duration);
            _alarm = new MissionAlarm();
            _alarmPercent.Value = 0;
            _alarmLevel.Value = 0; _emergency.Value = 0; _failure.Value = 0;
            _guardState.Value = GuardState.Patrol; _suspicion.Value = 0f; _spotted.Value = false;
            _guardStun.Value = 0f; _reinforcementOne.Value = default; _reinforcementTwo.Value = default;
            if (innerGuard != null) _innerGuardSnapshot.Value = GuardSnapshot.Capture(innerGuard);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) NetworkManager.OnClientDisconnectCallback -= RemoveReadyAgent;
            _intelRecovered.OnValueChanged -= ApplyIntel;
            ApplyIntel(_intelRecovered.Value, false);
            _controlProgress.OnValueChanged -= ApplyControls;
            ApplyControls(0, 0);
            if (IsBank)
            {
                _wires.OnValueChanged -= ApplySecurity;
                _breakers.OnValueChanged -= ApplySecurity;
                _vaultOpen.OnValueChanged -= ApplyVault;
                bankSecurity.Apply(0, 0);
                bankVault.SetOpen(false);
            }
            if (guard != null) guard.ResetPatrol(_guardPosition, _guardRotation);
            if (innerGuard != null) innerGuard.ResetPatrol(_innerGuardPosition, _innerGuardRotation);
            _reinforcements?.Reset(); _navigation?.Dispose(); _navigation = null;
        }

        public override void OnDestroy()
        { _reinforcements?.Dispose(); _navigation?.Dispose(); base.OnDestroy(); }

        private void ApplySecurity(int _, int __) => bankSecurity.Apply(_wires.Value, _breakers.Value);

        private void RemoveReadyAgent(ulong playerId)
        {
            _settledGuests.Remove(playerId);
            if (IsSpawned) _readyAgents.Remove(playerId);
        }

        [ServerRpc(RequireOwnership = false)]
        public void SetReadyServerRpc(bool ready, ServerRpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (Phase != MissionPhase.Briefing || sender == NetworkManager.ServerClientId ||
                !NetworkManager.ConnectedClients.ContainsKey(sender)) return;
            if (ready && !_readyAgents.Contains(sender)) _readyAgents.Add(sender);
            else if (!ready) _readyAgents.Remove(sender);
        }

        private void ApplyControls(int _, int progress)
        {
            if (controls == null) return;
            foreach (var control in controls) control.ApplyProgress(progress);
        }

        [ServerRpc(RequireOwnership = false)]
        public void UseControlServerRpc(int step, ServerRpcParams rpc = default)
        {
            if (Phase != MissionPhase.Playing || CurrentInstruction == null || step != _controlProgress.Value ||
                !NetworkLootItem.TryGetActor(NetworkManager, rpc.Receive.SenderClientId, out var actor) ||
                !actor.CanReach(controls[step].Target, NetworkLootInteractor.ServerReach)) return;
            _controlProgress.Value++;
        }

        private void ApplyVault(bool _, bool open)
        {
            bankVault.SetOpen(open);
            foreach (var dossier in dossiers) dossier.RefreshAvailability();
        }

        public bool IsTerminal(Collider collider) => collider.transform.IsChildOf(terminal.transform);

        private bool CanReachTerminal(NetworkPlayerMotor actor)
        {
            foreach (var collider in terminal.GetComponentsInChildren<Collider>())
                if (actor.CanReach(collider, NetworkLootInteractor.ServerReach)) return true;
            return false;
        }

        [ServerRpc(RequireOwnership = false)]
        public void SelectBankSwitchServerRpc(int channel, ServerRpcParams rpc = default)
        {
            if (!IsBank || Phase != MissionPhase.Playing || !bankSecurity.CanSelect(channel) ||
                !NetworkLootItem.TryGetActor(NetworkManager, rpc.Receive.SenderClientId, out var actor)) return;
            foreach (var control in bankSwitches)
            {
                if (control.Channel != channel ||
                    !actor.CanReach(control.GetComponent<Collider>(), NetworkLootInteractor.ServerReach)) continue;
                if (!bankSecurity.Select(channel, out bool wrongWire)) return;
                _wires.Value = bankSecurity.Wires;
                _breakers.Value = bankSecurity.Breakers;
                if (wrongWire)
                {
                    _alarm.Raise(.1f);
                    PublishAlarm();
                }
                return;
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void OpenBankVaultServerRpc(ServerRpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!IsBank || Phase != MissionPhase.Playing || !CamerasOffline || VaultAvailable ||
                !NetworkLootItem.TryGetActor(NetworkManager, sender, out var actor) || !CanReachVault(actor)) return;
            if (NetworkManager.ConnectedClientsList.Count > 1)
            {
                ulong requester = _vaultRequester.Value;
                if (requester == NoVaultRequester || Time.unscaledTime >= _vaultConfirmBy ||
                    !NetworkLootItem.TryGetActor(NetworkManager, requester, out var partner) || !CanReachVault(partner))
                {
                    _vaultRequester.Value = sender;
                    _vaultConfirmBy = Time.unscaledTime + VaultConfirmationSeconds;
                    return;
                }
                if (requester == sender) return;
            }
            _vaultRequester.Value = NoVaultRequester;
            _vaultOpen.Value = true;
        }

        private bool CanReachVault(NetworkPlayerMotor actor)
        {
            foreach (var collider in bankVault.GetComponentsInChildren<Collider>())
                if (actor.CanReach(collider, NetworkLootInteractor.ServerReach)) return true;
            return false;
        }

        public Vector3 SpawnPosition(int slot) => spawnPoint + Vector3.right * ((slot - 1.5f) * 1.1f);

        public bool StartMission(bool campaign = false)
        {
            if (!IsSpawned || !IsHost || Phase != MissionPhase.Briefing) return false;
            if (campaign)
            {
                var contract = CampaignContract.ForScene(_levelScene.name);
                if (!CampaignProgress.OpenLocal().IsUnlocked(contract)) return false;
                _campaignAttempt = Guid.NewGuid();
            }
            _phase.Value = MissionPhase.Playing;
            return true;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (!IsServer)
            {
                guard.ApplyReplica(_guardState.Value, _suspicion.Value, _spotted.Value, _guardStun.Value);
                if (innerGuard != null) _innerGuardSnapshot.Value.Apply(innerGuard);
                _reinforcementOne.Value.Apply(_reinforcements.Get(0)); _reinforcementTwo.Value.Apply(_reinforcements.Get(1)); return;
            }
            if (Phase != MissionPhase.Playing) return;
            if (VaultAwaitingPartner && Time.unscaledTime >= _vaultConfirmBy)
                _vaultRequester.Value = NoVaultRequester;
            float delta = Time.deltaTime;
            _navigation?.Tick(delta);
            if (IsBank && bankSecurity.AdvanceCameraTimer(delta))
            {
                _breakers.Value = bankSecurity.Breakers;
                _vaultRequester.Value = NoVaultRequester;
            }
            _remaining = Mathf.Max(0f, _remaining - delta);
            _seconds.Value = Mathf.CeilToInt(_remaining);
            bool spotted = false;
            bool anyStanding = false, canRecoverAlone = false;
            var targets = new System.Collections.Generic.List<GuardTarget>();
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var player = client.PlayerObject.GetComponent<NetworkPlayerMotor>();
                var health = player.GetComponent<NetworkPlayerHealth>();
                anyStanding |= !health.LocalHealth.IsIncapacitated;
                canRecoverAlone |= health.LocalHealth.IsAlive;
                targets.Add(new GuardTarget(player.transform, player.EyePosition, player.IsCrouched,
                    !player.IsCrouched && player.ObservedSpeed > 4f, health.LocalHealth));
                if (!player.IsDown && IsBank && bankSecurity.Detects(player.transform, player.EyePosition, player.IsCrouched))
                    spotted = true;
            }
            GuardTarget[] agents = targets.ToArray();
            spotted |= guard.TickSecurity(delta, agents, AlarmLevel);
            if (innerGuard != null)
            {
                spotted |= innerGuard.TickSecurity(delta, agents, AlarmLevel);
                _innerGuardSnapshot.Value = GuardSnapshot.Capture(innerGuard);
            }
            spotted |= _reinforcements.Tick(delta, AlarmLevel == 3, agents);
            _guardState.Value = guard.State; _suspicion.Value = guard.Suspicion; _spotted.Value = guard.SeesPlayer;
            _guardStun.Value = Mathf.Ceil(guard.StunRemaining * 10f) / 10f;
            _reinforcementOne.Value = GuardSnapshot.Capture(_reinforcements.Get(0));
            _reinforcementTwo.Value = GuardSnapshot.Capture(_reinforcements.Get(1));
            _alarm.Tick(delta, spotted); PublishAlarm();
            int failure = _remaining <= 0f ? 1 : _alarm.Expired ? 2 :
                !anyStanding && !(NetworkManager.ConnectedClientsList.Count == 1 && canRecoverAlone) ? 3 : 0;
            if (failure != 0) { _failure.Value = failure; _phase.Value = MissionPhase.Lost; }
        }

        private void PublishAlarm()
        {
            _alarmPercent.Value = Mathf.RoundToInt(_alarm.Value * 100f);
            _alarmLevel.Value = _alarm.Level;
            _peakAlarm = Mathf.Max(_peakAlarm, _alarm.Level);
            _emergency.Value = _alarm.Lockdown ? Mathf.CeilToInt(_alarm.EscapeRemaining) : 0;
        }

        public bool RaiseAlarm(float amount)
        {
            if (!IsSpawned || !IsServer || Phase != MissionPhase.Playing || !MissionAlarm.FinitePositive(amount)) return false;
            _alarm.Raise(amount); PublishAlarm(); return true;
        }

        public bool TryDefense(ulong sender, int guardId, Vector3 direction, DefenseState defense)
        {
            if (!IsSpawned || !IsServer || Phase != MissionPhase.Playing ||
                !NetworkLootItem.TryGetActor(NetworkManager, sender, out var actor) ||
                !DefenseState.TryHit(actor.transform, actor.EyePosition, direction, out var hit) ||
                hit != GetGuard(guardId) || !defense.TryUse(hit)) return false;
            RaiseAlarm(.15f); return true;
        }

        private void ApplyIntel(bool _, bool recovered)
        {
            if (_intel != null) _intel.SetRecovered(recovered);
        }

        [ServerRpc(RequireOwnership = false)]
        public void RecoverIntelServerRpc(ServerRpcParams rpc = default)
        {
            if (Phase != MissionPhase.Playing || _intel == null || IntelRecovered ||
                !NetworkLootItem.TryGetActor(NetworkManager, rpc.Receive.SenderClientId, out var actor) ||
                !actor.CanReach(_intel.Target, NetworkLootInteractor.ServerReach)) return;
            _intelRecovered.Value = true;
        }

        internal bool TryDeposit(NetworkLootItem loot, NetworkPlayerMotor actor)
        {
            if (Phase != MissionPhase.Playing || System.Array.IndexOf(dossiers, loot) < 0 ||
                !CanReachTerminal(actor)) return false;
            _deposited.Value++;
            return true;
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestExtractServerRpc(ServerRpcParams rpc = default)
        {
            if (Phase != MissionPhase.Playing || Deposited != Required || CurrentInstruction != null ||
                !NetworkLootItem.TryGetActor(NetworkManager, rpc.Receive.SenderClientId, out var actor) ||
                !CanReachTerminal(actor)) return;

            Bounds zone = extractionZone.bounds;
            if (IsBank)
            {
                Vector3 extracted = actor.transform.position;
                extracted.y = zone.center.y;
                if (zone.Contains(extracted)) CompleteMission();
                return;
            }
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) return;
                var teammate = client.PlayerObject.GetComponent<NetworkPlayerMotor>();
                if (!teammate.GetComponent<NetworkPlayerHealth>().LocalHealth.IsAlive) continue;
                Vector3 position = teammate.transform.position;
                position.y = zone.center.y;
                if (teammate.IsDown || !zone.Contains(position)) return;
            }
            CompleteMission();
        }

        private void CompleteMission()
        {
            if (_campaignAttempt != Guid.Empty)
                _payout.Value = new CampaignPayout(_campaignAttempt, _peakAlarm, Mathf.FloorToInt(_remaining), IntelRecovered);
            _phase.Value = MissionPhase.Won;
        }
    }

    public struct CampaignPayout : INetworkSerializable, IEquatable<CampaignPayout>
    {
        private ulong _attemptLow, _attemptHigh;
        public int PeakAlarm, Seconds;
        public bool RecoveredIntel;

        public bool Available => _attemptLow != 0 || _attemptHigh != 0;
        public Guid Attempt
        {
            get
            {
                byte[] bytes = new byte[16];
                BitConverter.GetBytes(_attemptLow).CopyTo(bytes, 0);
                BitConverter.GetBytes(_attemptHigh).CopyTo(bytes, 8);
                return new Guid(bytes);
            }
        }

        public CampaignPayout(Guid attempt, int alarm, int seconds, bool recoveredIntel)
        {
            var bytes = attempt.ToByteArray();
            _attemptLow = BitConverter.ToUInt64(bytes, 0);
            _attemptHigh = BitConverter.ToUInt64(bytes, 8);
            PeakAlarm = alarm;
            Seconds = seconds;
            RecoveredIntel = recoveredIntel;
        }

        public bool Equals(CampaignPayout other) => _attemptLow == other._attemptLow &&
            _attemptHigh == other._attemptHigh && PeakAlarm == other.PeakAlarm &&
            Seconds == other.Seconds && RecoveredIntel == other.RecoveredIntel;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref _attemptLow);
            serializer.SerializeValue(ref _attemptHigh);
            serializer.SerializeValue(ref PeakAlarm);
            serializer.SerializeValue(ref Seconds);
            serializer.SerializeValue(ref RecoveredIntel);
        }
    }
}
