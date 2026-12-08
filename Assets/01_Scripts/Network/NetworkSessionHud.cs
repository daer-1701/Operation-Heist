using OperationHeist.Player;
using OperationHeist.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OperationHeist.Network
{
    /// <summary>AW2-style host/client lobby, pause and mission HUD driven by real session state.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(HeistNetworkSession))]
    public sealed class NetworkSessionHud : MonoBehaviour
    {
        [SerializeField] private Camera lobbyCamera;
        private HeistNetworkSession _session;
        private CampaignContract _contract;
        private Scene _lobbyScene;
        private GameObject _eventSystem;
        private GameObject _lobby;
        private GameObject _pause;
        private GameObject _results;
        private Button _nextChapter, _resultsStop, _resultsSolo;
        private bool _codeRestored;
        private bool _continuationApplied;
        private Button _host;
        private Button _client;
        private Button _stop;
        private Button _solo;
        private Button _resume;
        private NetworkPlayerMotor _localMotor;
        private Button _start;
        private Button _ready;
        private Text _readyLabel;
        private Text _hint;
        private Text _reticle;
        private Canvas _canvas;
        private Text _status;
        private Text _lobbyTitle;
        private InputField _roomCode;
        private Button _copyCode;
        private Text _copyLabel;
        private float _codeCopiedUntil;
        private Font _font;
        private AudioSource _feedback;
        private GameObject _gameplayHud;
        private Text _gameplayHint, _gameplayAction, _gameplayClock, _gameplayAlarm, _gameplayEmergency;
        private Text _gameplayDefense, _gameplayLoot, _gameplayHelp, _team;
        private Image _alarmRule;
        private Text _resultsTag, _resultsTitle, _resultsBody, _resultsReward, _resultsDebrief;
        private NetworkLootItem _lastCarried;
        private MissionPhase _lastPhase;
        private int _lastDeposited;
        private int _lastAlarm;
        private bool _lastIntel;
        private Button _mode;
        private Text _modeLabel;
        private bool _campaignRequested;
        private bool _campaignEligible;
        private System.Guid _savedAttempt;
        private string _resultNotice;
        private float _nextSave;
        private static readonly Color Paper = MissionHudStyle.Paper;
        private static readonly Color Muted = MissionHudStyle.Muted;
        private static readonly Color Sage = MissionHudStyle.Sage;

        private void Awake()
        {
            _session = GetComponent<HeistNetworkSession>();
            _lobbyScene = gameObject.scene;
            _contract = CampaignContract.ForScene(_lobbyScene.name);
            _font = MissionHudStyle.ResolveFont();
            _feedback = ContractSfx.CreateSource(gameObject, false);
            Build();
        }

        public void Configure(Camera backgroundCamera) => lobbyCamera = backgroundCamera;

        private void Start()
        {
            if (EventSystem.current == null)
                _eventSystem = new GameObject("Coop EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            AudioListener.volume = PlayerPrefs.GetFloat("OH.MasterVolume", 1f);
            Refresh();
        }

        private void Update()
        {
            bool visible = SceneManager.GetActiveScene() == _lobbyScene;
            if (_canvas.gameObject.activeSelf != visible)
                _canvas.gameObject.SetActive(visible);
            if (visible) Refresh();
        }

        private void OnDestroy()
        {
            if (_eventSystem != null) Destroy(_eventSystem);
        }

        private void Build()
        {
            var root = new GameObject("NetworkSessionHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            BuildLobby(root.transform);
            BuildPause(root.transform);
            BuildResults(root.transform);
            string title = _contract == null ? "OPERATION HEIST" : _contract.Title.ToUpperInvariant();
            BuildGameplayHud(root.transform, title);
        }

        private void BuildLobby(Transform parent)
        {
            var lobby = Box(parent, "Lobby", Vector2.zero, Vector2.zero, MissionHudStyle.Overlay);
            Stretch(lobby);
            _lobby = lobby.gameObject;

            MissionHudStyle.KeyBadge(lobby, "ESC", new Vector2(0, 1), new Vector2(64, -48), 24f);
            _lobbyTitle = Label(lobby, "Title", "SALA ONLINE", new Vector2(108, -48), new Vector2(700, 32), 22, Paper);
            Label(lobby, "Brand", "OPERATION HEIST", new Vector2(64, -100), new Vector2(600, 36), 28, Sage);

            _status = Label(lobby, "Status", "", new Vector2(64, -180), new Vector2(900, 56), 22, Paper);
            _status.alignment = TextAnchor.UpperLeft;
            _hint = Label(lobby, "Hint", "", new Vector2(64, -250), new Vector2(900, 56), 18, Muted);
            _hint.alignment = TextAnchor.UpperLeft;

            _roomCode = Field(lobby, "RoomCode", new Vector2(64, -340), new Vector2(520, 44), "CÓDIGO DE SALA");
            _host = TypoButton(lobby, "Host", "CREAR SALA", new Vector2(64, -420), new Vector2(420, 48), 28,
                () => _ = _session.CreateOnlineRoomAsync());
            _client = TypoButton(lobby, "Client", "UNIRSE", new Vector2(64, -480), new Vector2(420, 44), 24,
                () => _ = _session.JoinOnlineRoomAsync(_roomCode.text));
            _solo = TypoButton(lobby, "Solo", "‹  VOLVER AL CONTRATO", new Vector2(64, -560), new Vector2(480, 40), 20, ReturnToSolo);

            _copyCode = TypoButton(lobby, "CopyRoomCode", "COPIAR CÓDIGO", new Vector2(64, -340), new Vector2(640, 44), 22, CopyRoomCode);
            _copyLabel = _copyCode.GetComponentInChildren<Text>();
            _mode = TypoButton(lobby, "CampaignMode", "MODO   PRÁCTICA ONLINE", new Vector2(64, -410), new Vector2(720, 44), 22,
                () =>
                {
                    _campaignRequested = !_campaignRequested;
                    _campaignEligible = !_campaignRequested || CampaignProgress.OpenLocal().IsUnlocked(_contract);
                });
            _modeLabel = _mode.GetComponentInChildren<Text>();
            _start = TypoButton(lobby, "StartMission", "EMPEZAR MISIÓN", new Vector2(64, -480), new Vector2(480, 52), 28,
                () => _session.Depot.StartMission(_campaignRequested));
            _ready = TypoButton(lobby, "Ready", "ESTOY LISTO", new Vector2(64, -480), new Vector2(480, 52), 28,
                () => _session.Depot.SetReadyServerRpc(!_session.Depot.IsReady(_session.Manager.LocalClientId)));
            _readyLabel = _ready.GetComponentInChildren<Text>();
            _stop = TypoButton(lobby, "Stop", "CERRAR SESIÓN", new Vector2(64, -560), new Vector2(420, 40), 20,
                () => _session.ShutdownSession());
        }

        private void BuildPause(Transform parent)
        {
            var pause = Box(parent, "PauseMenu", Vector2.zero, Vector2.zero, MissionHudStyle.Overlay);
            Stretch(pause);
            _pause = pause.gameObject;
            _resume = TypoButton(pause, "Resume", "REANUDAR", new Vector2(120, -300), new Vector2(640, 64), 48,
                () => _localMotor?.Resume());
            TypoButton(pause, "PauseStop", "CERRAR SESIÓN", new Vector2(120, -420), new Vector2(480, 40), 22,
                () => _session.ShutdownSession());
            TypoButton(pause, "PauseSolo", "VOLVER AL CONTRATO", new Vector2(120, -480), new Vector2(480, 40), 22, ReturnToSolo);
            _pause.SetActive(false);
        }

        private void BuildResults(Transform parent)
        {
            var results = Box(parent, "Results", Vector2.zero, Vector2.zero, MissionHudStyle.Overlay);
            Stretch(results);
            _results = results.gameObject;
            _resultsTag = Label(results, "Tag", "CONTRATO COMPLETADO", new Vector2(120, -220), new Vector2(900, 32), 20, Sage);
            _resultsTitle = Label(results, "Title", "EXTRACCIÓN CONFIRMADA", new Vector2(120, -270), new Vector2(1100, 64), 48, Paper);
            _resultsTitle.fontStyle = FontStyle.Bold;
            _resultsBody = Label(results, "Body", "", new Vector2(120, -360), new Vector2(900, 100), 22, MissionHudStyle.PaperDim);
            _resultsBody.alignment = TextAnchor.UpperLeft;
            _resultsReward = Label(results, "Reward", "", new Vector2(120, -480), new Vector2(700, 36), 22, Sage);
            _resultsDebrief = Label(results, "Debrief", "", new Vector2(120, -525), new Vector2(1100, 48), 20, Paper);
            _resultsDebrief.alignment = TextAnchor.UpperLeft;
            _nextChapter = TypoButton(results, "NextChapter", "SIGUIENTE CAPÍTULO", new Vector2(120, -580),
                new Vector2(500, 48), 26, () => _ = _session.AdvanceAsync());
            _resultsStop = TypoButton(results, "ResultsStop", "CERRAR SESIÓN", new Vector2(120, -655), new Vector2(420, 48), 24,
                () => _session.ShutdownSession());
            _resultsSolo = TypoButton(results, "ResultsSolo", "VOLVER AL CONTRATO", new Vector2(120, -720), new Vector2(420, 40), 20, ReturnToSolo);
            _results.SetActive(false);
        }

        private void BuildGameplayHud(Transform parent, string title)
        {
            var hud = new GameObject("MissionHUD", typeof(RectTransform)).GetComponent<RectTransform>();
            hud.SetParent(parent, false);
            Stretch(hud);
            _gameplayHud = hud.gameObject;
            _gameplayHud.SetActive(false);

            MissionHudStyle.Label(hud, "Contract", _font, MissionHudStyle.TopLeft, new Vector2(40, -36),
                new Vector2(750, 28), 18, MissionHudStyle.Sage, TextAnchor.MiddleLeft, title);
            _gameplayHint = MissionHudStyle.Label(hud, "Objective", _font, MissionHudStyle.TopLeft, new Vector2(40, -66),
                new Vector2(740, 90), 20, MissionHudStyle.PaperDim, TextAnchor.UpperLeft);
            _gameplayClock = MissionHudStyle.Label(hud, "Clock", _font, MissionHudStyle.TopRight, new Vector2(-40, -30),
                new Vector2(340, 44), 36, MissionHudStyle.Paper, TextAnchor.MiddleRight);
            _gameplayAlarm = MissionHudStyle.Label(hud, "Alarm", _font, MissionHudStyle.TopRight, new Vector2(-40, -74),
                new Vector2(340, 24), 16, MissionHudStyle.Muted, TextAnchor.MiddleRight);
            _alarmRule = Box(hud, "AlarmRule", new Vector2(-40, -68), new Vector2(120, 1), MissionHudStyle.Line).GetComponent<Image>();
            var alarmRect = _alarmRule.rectTransform;
            alarmRect.anchorMin = alarmRect.anchorMax = alarmRect.pivot = MissionHudStyle.TopRight;
            _gameplayEmergency = MissionHudStyle.Label(hud, "Emergency", _font, MissionHudStyle.TopLeft, new Vector2(40, -88),
                new Vector2(520, 28), 18, MissionHudStyle.Danger, TextAnchor.MiddleLeft);
            _team = MissionHudStyle.Label(hud, "Team", _font, Vector2.right, new Vector2(-40, 36),
                new Vector2(520, 26), 17, MissionHudStyle.Muted, TextAnchor.MiddleRight);
            _gameplayLoot = MissionHudStyle.Label(hud, "Loot", _font, Vector2.right, new Vector2(-40, 68),
                new Vector2(380, 28), 20, MissionHudStyle.Paper, TextAnchor.MiddleRight);
            _gameplayDefense = MissionHudStyle.Label(hud, "Defense", _font, MissionHudStyle.BottomLeft, new Vector2(40, 92),
                new Vector2(760, 26), 17, MissionHudStyle.Muted, TextAnchor.MiddleLeft);
            _gameplayHelp = MissionHudStyle.Label(hud, "Help", _font, MissionHudStyle.BottomCenter, new Vector2(0, 120),
                new Vector2(760, 26), 16, MissionHudStyle.Muted, TextAnchor.MiddleCenter,
                "MANTÉN F JUNTO A UN ALIADO DERRIBADO PARA REANIMARLO.");
            _reticle = MissionHudStyle.Label(hud, "Reticle", _font, MissionHudStyle.Center, Vector2.zero,
                new Vector2(32, 32), 24, MissionHudStyle.Paper, TextAnchor.MiddleCenter, "·");
            _gameplayAction = MissionHudStyle.Label(hud, "Prompt", _font, MissionHudStyle.Center, new Vector2(0, -46),
                new Vector2(850, 36), 22, MissionHudStyle.Paper, TextAnchor.MiddleCenter);
        }

        private void CopyRoomCode()
        {
            if (string.IsNullOrEmpty(_session.RoomCode)) return;
            GUIUtility.systemCopyBuffer = _session.RoomCode;
            _codeCopiedUntil = Time.unscaledTime + 2f;
        }

        private void ReturnToSolo()
        {
            if (_session.IsConnecting || _session.Manager.ShutdownInProgress) return;
            var scene = (_contract ?? CampaignContract.Depot).Scene;
            if (_session.IsListening) _session.ShutdownSession();
            if (_session != null) Destroy(_session.gameObject);
            SceneManager.LoadScene(scene);
        }

        private void Refresh()
        {
            var manager = _session.Manager;
            var player = manager.LocalClient?.PlayerObject;
            if (lobbyCamera != null) lobbyCamera.enabled = player == null;
            bool listening = _session.IsListening;
            var depot = _session.Depot;
            bool inMission = listening && depot != null && depot.IsSpawned;
            _localMotor = player == null ? null : player.GetComponent<NetworkPlayerMotor>();
            bool playing = _localMotor != null && _localMotor.IsPlaying;
            bool menuOpen = playing && _localMotor.MenuOpen;
            bool aiming = playing && !menuOpen && _localMotor.Controller.IsCursorCaptured;
            bool finished = inMission && (depot.Phase == MissionPhase.Won || depot.Phase == MissionPhase.Lost);
            bool showGameplay = inMission && playing && !menuOpen && depot.Phase == MissionPhase.Playing;
            bool showLobby = !playing && !finished;
            bool showPause = menuOpen && !finished;
            bool showResults = finished;

            _lobby.SetActive(showLobby);
            _pause.SetActive(showPause);
            _results.SetActive(showResults);
            _gameplayHud.SetActive(showGameplay);
            _reticle.enabled = aiming;

            string contractTitle = _contract == null ? "OPERATION HEIST" : _contract.Title.ToUpperInvariant();
            if (_lobbyTitle != null)
                _lobbyTitle.text = listening ? contractTitle + "  ·  ONLINE" : "SALA ONLINE";

            if (!_continuationApplied && _session.ContinueCampaign && _session.IsHost && _contract != null)
            {
                _continuationApplied = true;
                _campaignRequested = true;
                _campaignEligible = CampaignProgress.OpenLocal().IsUnlocked(_contract);
            }
            bool chooseMode = inMission && _session.IsHost && depot.Phase == MissionPhase.Briefing && _contract != null;
            _mode.gameObject.SetActive(showLobby && chooseMode);
            if (chooseMode)
                _modeLabel.text = _campaignRequested ? "MODO   CAMPAÑA COOPERATIVA   ›" : "MODO   PRÁCTICA ONLINE   ›";

            bool shareCode = showLobby && !playing && _session.RoomCode != null &&
                (depot == null || depot.Phase == MissionPhase.Briefing);
            _copyCode.gameObject.SetActive(shareCode);
            if (shareCode)
                _copyLabel.text = _session.RoomCode + (Time.unscaledTime < _codeCopiedUntil ? "   ·   COPIADO" : "   ·   COPIAR CÓDIGO");
            else _codeCopiedUntil = 0f;

            _roomCode.gameObject.SetActive(showLobby && !listening);
            if (!_codeRestored && _session.RejoinCode != null)
            {
                _roomCode.text = _session.RejoinCode;
                _codeRestored = true;
            }
            bool canConnect = !_session.Rejoining && !_session.IsConnecting && !manager.ShutdownInProgress;
            _roomCode.interactable = _host.interactable = _client.interactable = _solo.interactable = canConnect;
            _host.gameObject.SetActive(showLobby && !listening);
            _client.gameObject.SetActive(showLobby && !listening);
            _solo.gameObject.SetActive(showLobby && !listening && _session.Depot != null);
            _stop.gameObject.SetActive(showLobby && listening);
            _resume.gameObject.SetActive(showPause);
            _start.gameObject.SetActive(showLobby && inMission && _session.IsHost && depot.Phase == MissionPhase.Briefing);
            _ready.gameObject.SetActive(showLobby && inMission && !_session.IsHost && depot.Phase == MissionPhase.Briefing && player != null);
            if (_ready.gameObject.activeSelf) _readyLabel.text = depot.IsReady(manager.LocalClientId) ? "CANCELAR LISTO" : "ESTOY LISTO";
            _start.interactable = !_session.Manager.ShutdownInProgress;
            _stop.interactable = !_session.Manager.ShutdownInProgress;

            var events = EventSystem.current;
            if (events != null)
            {
                var selected = events.currentSelectedGameObject;
                if (playing && !menuOpen && !finished && selected != null) events.SetSelectedGameObject(null);
                else if (showPause && (selected == null || !selected.activeInHierarchy))
                    events.SetSelectedGameObject(_resume.gameObject);
                else if (showLobby && (selected == null || !selected.activeInHierarchy))
                    events.SetSelectedGameObject(!listening ? (canConnect ? _host.gameObject : null) :
                        _start.gameObject.activeSelf ? _start.gameObject :
                        _ready.gameObject.activeSelf ? _ready.gameObject : _stop.gameObject);
            }

            if (finished)
            {
                bool won = depot.Phase == MissionPhase.Won;
                if (won && depot.Payout.Available && _savedAttempt != depot.Payout.Attempt)
                {
                    SaveCampaignReward(depot.Payout);
                    if (!_session.IsHost && _savedAttempt == depot.Payout.Attempt)
                        depot.ConfirmResultServerRpc();
                }
                _resultsStop.interactable = _resultsSolo.interactable = !_session.Advancing;
                bool hasNext = won && _contract?.Next != null;
                _nextChapter.gameObject.SetActive(hasNext && _session.IsHost && _session.RoomCode != null);
                _nextChapter.interactable = !_session.Advancing && !depot.WaitingForProfiles &&
                    (!depot.Payout.Available || _savedAttempt == depot.Payout.Attempt);
                _resultsTag.text = won ? "CONTRATO COMPLETADO" : "OPERACIÓN INTERRUMPIDA";
                _resultsTag.color = won ? Sage : MissionHudStyle.Danger;
                _resultsTitle.text = won ? "EXTRACCIÓN CONFIRMADA" : "OPERACIÓN FALLIDA";
                _resultsTitle.color = won ? Paper : MissionHudStyle.Danger;
                _resultsBody.text = won
                    ? $"Botín  {depot.Deposited}/{depot.Required}    ·    Tiempo  {MissionHudStyle.Clock(depot.Seconds)}"
                    : depot.FailureReason + $"\nBotín  {depot.Deposited}/{depot.Required}";
                _resultsDebrief.text = won && depot.Payout.Available && _contract != null
                    ? _contract.Debrief : string.Empty;
                if (hasNext && !_session.IsHost)
                    _resultsDebrief.text = "El anfitrión puede llevar al equipo a " + _contract.Next.Title + ".";
                if (hasNext && depot.WaitingForProfiles)
                    _resultsDebrief.text = "Esperando a que el equipo confirme sus resultados…";
                if (!string.IsNullOrEmpty(_session.AdvanceStatus)) _resultsDebrief.text = _session.AdvanceStatus;
                _resultsReward.text = won
                    ? (_resultNotice ?? (depot.Payout.Available ? "" : "Práctica online sin recompensa de campaña."))
                    : "Cierra la sesión para volver al briefing.";
                return;
            }

            if (inMission && depot.Phase != MissionPhase.Briefing)
            {
                _status.text = $"BOTÍN  {depot.Deposited}/{depot.Required}   ·   {MissionHudStyle.Clock(depot.Seconds)} · ALERTA {depot.AlarmLevel}";
                if (depot.Phase == MissionPhase.Playing && player != null)
                {
                    var defense = player.GetComponent<NetworkReviveInteractor>();
                    _gameplayDefense.text = "Q DEFENSA " + defense.DefenseUses + "/3 · " + Mathf.CeilToInt(defense.DefenseCooldown) +
                        "s · REFUERZOS " + depot.ReinforcementCount;
                }
                var carried = player == null ? null : NetworkLootItem.FindCarried(manager, player.OwnerClientId);
                UpdateFeedback(depot, carried);
                if (playing)
                {
                    int allies = 0;
                    int down = 0;
                    foreach (var teammate in manager.SpawnManager.PlayerObjects)
                    {
                        if (teammate == player) continue;
                        allies++;
                        if (teammate.TryGetComponent(out NetworkPlayerHealth allyHealth) && allyHealth.ReplicatedIncapacitated) down++;
                    }
                    _team.text = allies == 0 ? "Sin compañeros conectados" :
                        $"Equipo · {allies - down}/{allies} compañeros en pie";
                }
                string instruction = GetGameplayInstruction(depot, carried);
                _hint.text = instruction;
                if (depot.Phase == MissionPhase.Playing)
                {
                    var health = player == null ? null : player.GetComponent<NetworkPlayerHealth>();
                    bool incapacitated = health != null && health.ReplicatedIncapacitated;
                    if (incapacitated)
                    {
                        if (!health.LocalHealth.IsAlive) _hint.text = "Fuera de combate. Espera la extracción del equipo.";
                        else if (manager.SpawnManager.PlayerObjects.Count == 1)
                            _hint.text = health.SelfRecoveryAvailable ? "Mantén F para recuperarte. Un uso por misión."
                                : "Sin recuperaciones disponibles.";
                        else _hint.text = "Derribado. Un compañero debe acercarse y mantener F.";
                    }
                    bool reviving = !incapacitated && health != null && health.ReviveProgress > 0f;
                    if (reviving) _hint.text = "Reanimando · mantén F";

                    if (showGameplay)
                    {
                        _gameplayClock.text = MissionHudStyle.Clock(depot.Seconds);
                        _gameplayClock.color = depot.Seconds <= 10 ? MissionHudStyle.Danger
                            : depot.Seconds <= 60 ? new Color(.92f, .72f, .42f) : MissionHudStyle.Paper;
                        _gameplayLoot.text = $"BOTÍN  {depot.Deposited}/{depot.Required}";
                        _gameplayAlarm.text = $"ALARMA {depot.AlarmLevel}";
                        bool emergency = depot.AlarmLevel == 3;
                        _gameplayAlarm.color = emergency ? MissionHudStyle.Danger : MissionHudStyle.Muted;
                        if (_alarmRule != null)
                            _alarmRule.color = emergency ? MissionHudStyle.Danger : MissionHudStyle.Line;
                        _gameplayEmergency.enabled = emergency || depot.Seconds <= 60;
                        if (emergency)
                            _gameplayEmergency.text = "EVACUACIÓN DE EMERGENCIA  ·  " + MissionHudStyle.Clock(depot.EmergencyRemaining);
                        else if (depot.Seconds <= 10)
                            _gameplayEmergency.text = "ÚLTIMOS SEGUNDOS";
                        else if (depot.Seconds <= 60)
                            _gameplayEmergency.text = "QUEDA MENOS DE UN MINUTO";
                        _gameplayHint.text = incapacitated || reviving ? _hint.text : instruction;
                        _gameplayHelp.enabled = !incapacitated && !reviving;
                        _gameplayAction.text = aiming && !incapacitated && !reviving
                            ? _localMotor.GetComponent<NetworkLootInteractor>()?.FocusedHint(carried) ?? "" : "";
                        _reticle.color = _gameplayAction.text.Length > 0 ? MissionHudStyle.Paper : MissionHudStyle.PaperDim;
                    }
                }
                return;
            }

            _lastPhase = MissionPhase.Briefing;
            _resultNotice = null;
            _nextSave = 0;
            _lastCarried = null;
            _lastAlarm = _lastDeposited = 0;
            _lastIntel = false;
            _status.text = _session.StatusMessage;
            if (inMission && player != null)
                _status.text += $"\n{depot.ReadyAgents}/{manager.SpawnManager.PlayerObjects.Count} agentes listos";
            _hint.text = !listening ? "Pega el código del anfitrión o crea una sala de hasta 4 agentes." :
                inMission ? (depot.CurrentInstruction ?? "Reúne al equipo y recuperen el botín antes de evacuar.") :
                _session.Depot == null ? "E recoge y deposita · G devuelve la carga\nH prueba daño · F reanima · Esc abre el menú" :
                "Esperando a que se sincronice la sesión.";
            if (chooseMode && _campaignRequested && !_campaignEligible)
            {
                _start.interactable = false;
                _hint.text = "Termina el capítulo anterior para jugar en campaña. La práctica sigue disponible.";
            }
        }

        private void SaveCampaignReward(CampaignPayout payout)
        {
            if (!payout.Available || _contract == null || Time.unscaledTime < _nextSave) return;
            var attempt = payout.Attempt;
            if (_savedAttempt == attempt) return;
            _nextSave = Time.unscaledTime + 2f;
            var progress = CampaignProgress.OpenLocal();
            if (progress.Available && !progress.IsUnlocked(_contract))
            {
                _savedAttempt = attempt;
                _resultNotice = "Completa el capítulo anterior para acreditar este golpe.";
                return;
            }
            if (progress.TryReward(_contract, attempt, payout.PeakAlarm, payout.Seconds, out var reward,
                recoveredIntel: payout.RecoveredIntel))
            {
                _savedAttempt = attempt;
                _resultNotice = reward.Credits > 0 ? $"+{reward.Credits} CR  /  +{reward.Experience} XP" : "Progreso acreditado.";
            }
            else _resultNotice = "Guardado pendiente. Reintentando…";
        }

        private void UpdateFeedback(NetworkDepotMission mission, NetworkLootItem held)
        {
            if (held != null && _lastCarried != held)
                _feedback.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Bundle), .38f);
            if (_lastDeposited < mission.Deposited || (!_lastIntel && mission.IntelRecovered) || (_lastPhase != mission.Phase && mission.Phase == MissionPhase.Won))
                _feedback.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Chime), .45f);
            if (_lastAlarm < 3 && mission.AlarmLevel == 3)
                _feedback.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Alarm), .44f);
            _lastCarried = held;
            _lastIntel = mission.IntelRecovered;
            _lastAlarm = mission.AlarmLevel;
            _lastDeposited = mission.Deposited;
            _lastPhase = mission.Phase;
        }

        private static string GetBankInstruction(NetworkDepotMission mission)
        {
            return !mission.AccessGranted ? "Conecta los cables del pasillo derecho: 2–4–1–3." :
                !mission.CamerasOffline ? "Activa los interruptores hasta obtener el estado 101." :
                !mission.VaultAvailable ? "Cámaras desconectadas. Acérquense a la bóveda y confirmen con E." :
                "Recoge el expediente y vuelve al terminal.";
        }

        private static string GetGameplayInstruction(NetworkDepotMission mission, NetworkLootItem carried) =>
            carried != null ? $"Carga: {carried.DisplayName}\nE en terminal · G devuelve la carga" :
            mission.Deposited == mission.Required ? (mission.IsBank ? "Entra en la zona del terminal y pulsa E para evacuar." :
                "Reúne al equipo ante el terminal. Míralo y pulsa E para evacuar.") :
            mission.IsBank ? GetBankInstruction(mission) : mission.CurrentInstruction ?? "Recoge el botín y llévalo al terminal.";

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = MissionHudStyle.WhiteSprite();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private Text Label(Transform parent, string name, string text, Vector2 pos, Vector2 size, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var label = go.GetComponent<Text>();
            label.font = _font;
            label.fontSize = fontSize;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            label.alignment = TextAnchor.MiddleLeft;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, .5f);
            outline.effectDistance = new Vector2(1f, -1f);
            return label;
        }

        private InputField Field(Transform parent, string name, Vector2 pos, Vector2 size, string placeholder)
        {
            var box = Box(parent, name, pos, size, new Color(.08f, .08f, .08f, .85f));
            box.GetComponent<Image>().raycastTarget = true;
            var textPosition = new Vector2(12, -8);
            var textSize = size - new Vector2(24, 16);
            var guide = Label(box, "Placeholder", placeholder, textPosition, textSize, 18, Muted);
            var text = Label(box, "Text", "", textPosition, textSize, 18, Paper);
            text.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = guide;
            field.characterLimit = 24;
            return field;
        }

        private Button TypoButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size, int fontSize,
            UnityEngine.Events.UnityAction action)
        {
            var box = Box(parent, name, pos, size, new Color(1f, 1f, 1f, .03f));
            var button = box.gameObject.AddComponent<Button>();
            var graphic = box.GetComponent<Image>();
            graphic.raycastTarget = true;
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.15f);
            colors.selectedColor = new Color(1.3f, 1.3f, 1.22f);
            colors.pressedColor = Muted;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                _feedback.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Latch), .26f);
                action();
            });
            var label = Label(box, "Label", caption, Vector2.zero, size, fontSize, Paper);
            label.alignment = TextAnchor.MiddleLeft;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8, 0);
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
