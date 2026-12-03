using OperationHeist.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OperationHeist.Network
{
    /// <summary>Minimal Host/Client controls driven by real session state.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(HeistNetworkSession))]
    public sealed class NetworkSessionHud : MonoBehaviour
    {
        [SerializeField] private Camera lobbyCamera;
        private HeistNetworkSession _session;
        private CampaignContract _contract;
        private Scene _lobbyScene;
        private GameObject _eventSystem;
        private RectTransform _panel;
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
        private InputField _roomCode;
        private Button _copyCode;
        private Text _copyLabel;
        private float _codeCopiedUntil;
        private Font _font;
        private AudioSource _feedback;
        private Text _team;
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
        private static readonly Color Amber = new(.96f, .78f, .48f);
        private static readonly Color Paper = new(.90f, .94f, .93f);
        private static readonly Color Muted = new(.66f, .74f, .75f);
        private static readonly Color Ink = new(.045f, .060f, .063f, .94f);
        private static readonly Color Teal = new(.36f, .72f, .65f);

        private void Awake()
        {
            _session = GetComponent<HeistNetworkSession>();
            _lobbyScene = gameObject.scene;
            _contract = CampaignContract.ForScene(_lobbyScene.name);
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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

            _panel = Box(root.transform, "Panel", new Vector2(24, -24), new Vector2(560, 262), Ink);
            Box(_panel, "SessionAccent", Vector2.zero, new Vector2(560, 4), Teal).GetComponent<Image>().raycastTarget = false;
            string title = _contract == null ? "OPERATION HEIST  /  RED" : _contract.Title.ToUpperInvariant() + "  ·  ONLINE";
            Label(_panel, "Title", title, new Vector2(18, -16), new Vector2(520, 28), 22, Amber).fontStyle = FontStyle.Bold;
            _status = Label(_panel, "Status", "", new Vector2(18, -54), new Vector2(520, 48), 20, Paper);
            _hint = Label(_panel, "Hint", "", new Vector2(18, -108), new Vector2(520, 52), 19, Muted);
            _team = Label(_panel, "Team", "", new Vector2(18, -167), new Vector2(520, 27), 19, Teal);
            _roomCode = Field(_panel, "RoomCode", new Vector2(18, -165), new Vector2(520, 34), "Código de sala");
            _host = Button(_panel, "Host", "CREAR SALA", new Vector2(18, -207), new Vector2(164, 40),
                () => _ = _session.CreateOnlineRoomAsync());
            _client = Button(_panel, "Client", "UNIRSE", new Vector2(196, -207), new Vector2(164, 40),
                () => _ = _session.JoinOnlineRoomAsync(_roomCode.text));
            _copyCode = Button(_panel, "CopyRoomCode", "", new Vector2(18, -277), new Vector2(520, 40),
                CopyRoomCode);
            _copyLabel = _copyCode.GetComponentInChildren<Text>();
            _solo = Button(_panel, "Solo", "VOLVER", new Vector2(374, -207), new Vector2(164, 40),
                ReturnToSolo);
            _start = Button(_panel, "StartMission", "INICIAR MISIÓN", new Vector2(18, -165), new Vector2(244, 40), () => _session.Depot.StartMission(_campaignRequested));
            _ready = Button(_panel, "Ready", "ESTOY LISTO", new Vector2(18, -165), new Vector2(244, 40),
                () => _session.Depot.SetReadyServerRpc(!_session.Depot.IsReady(_session.Manager.LocalClientId)));
            _readyLabel = _ready.GetComponentInChildren<Text>();
            _resume = Button(_panel, "Resume", "REANUDAR", new Vector2(18, -165), new Vector2(244, 40),
                () => _localMotor?.Resume());
            _stop = Button(_panel, "Stop", "CERRAR SESIÓN", new Vector2(294, -165), new Vector2(244, 40), () => _session.ShutdownSession());

            _mode = Button(_panel, "CampaignMode", "", new Vector2(18, -230), new Vector2(520, 39),
                () =>
                {
                    _campaignRequested = !_campaignRequested;
                    _campaignEligible = !_campaignRequested || CampaignProgress.OpenLocal().IsUnlocked(_contract);
                });
            _modeLabel = _mode.GetComponentInChildren<Text>();
            _reticle = Label(root.transform, "Reticle", "+", Vector2.zero, new Vector2(32, 32), 25, Color.white);
            var center = _reticle.rectTransform;
            center.anchorMin = center.anchorMax = center.pivot = Vector2.one * .5f;
            center.anchoredPosition = Vector2.zero;
            _reticle.alignment = TextAnchor.MiddleCenter;
        }

        private void CopyRoomCode()
        {
            if (string.IsNullOrEmpty(_session.RoomCode)) return;
            GUIUtility.systemCopyBuffer = _session.RoomCode;
            _codeCopiedUntil = Time.unscaledTime + 2f;
        }

        private void ReturnToSolo()
        {
            if (_session.IsConnecting || _session.IsListening || _session.Manager.ShutdownInProgress) return;
            Destroy(_session.gameObject);
            SceneManager.LoadScene((_contract ?? CampaignContract.Depot).Scene);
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
            bool aiming = playing && _localMotor.Controller.IsCursorCaptured;
            bool showActions = listening && (!playing || menuOpen);
            _reticle.enabled = aiming;
            bool chooseMode = inMission && _session.IsHost && depot.Phase == MissionPhase.Briefing && _contract != null;
            _mode.gameObject.SetActive(chooseMode);
            if (chooseMode)
                _modeLabel.text = _campaignRequested ? "MODO   CAMPAÑA COOPERATIVA" : "MODO   PRÁCTICA ONLINE";
            bool shareCode = showActions && !playing && _session.RoomCode != null &&
                (depot == null || depot.Phase == MissionPhase.Briefing);
            _copyCode.gameObject.SetActive(shareCode);
            if (shareCode)
            {
                float copyY = chooseMode ? -277 : -215;
                _copyCode.GetComponent<RectTransform>().anchoredPosition = new Vector2(18, copyY);
                _copyLabel.text = _session.RoomCode + (Time.unscaledTime < _codeCopiedUntil ? "   ·   COPIADO" : "   ·   COPIAR CÓDIGO");
            }
            else _codeCopiedUntil = 0f;
            _panel.sizeDelta = new Vector2(560, shareCode ? (chooseMode ? 333 : 272) :
                chooseMode ? 285 : !listening ? 262 : showActions || playing ? 220 : 162);
            _team.gameObject.SetActive(inMission && playing && !showActions);
            _roomCode.gameObject.SetActive(!listening);
            bool canConnect = !_session.IsConnecting && !manager.ShutdownInProgress;
            _roomCode.interactable = _host.interactable = _client.interactable = _solo.interactable = canConnect;
            _host.gameObject.SetActive(!listening);
            _client.gameObject.SetActive(!listening);
            _stop.gameObject.SetActive(showActions);
            _resume.gameObject.SetActive(menuOpen);
            _solo.gameObject.SetActive(!listening && _session.Depot != null);
            _start.gameObject.SetActive(inMission && _session.IsHost && depot.Phase == MissionPhase.Briefing);
            _ready.gameObject.SetActive(inMission && !_session.IsHost && depot.Phase == MissionPhase.Briefing && player != null);
            if (_ready.gameObject.activeSelf) _readyLabel.text = depot.IsReady(manager.LocalClientId) ? "CANCELAR LISTO" : "ESTOY LISTO";
            _start.interactable = !_session.Manager.ShutdownInProgress;
            _stop.interactable = !_session.Manager.ShutdownInProgress;
            var events = EventSystem.current;
            if (events != null)
            {
                var selected = events.currentSelectedGameObject;
                if (playing && !menuOpen && selected != null) events.SetSelectedGameObject(null);
                else if ((!listening || showActions) && (selected == null || !selected.activeInHierarchy))
                    events.SetSelectedGameObject(!listening ? (canConnect ? _host.gameObject : null) :
                        _start.gameObject.activeSelf ? _start.gameObject : _ready.gameObject.activeSelf ? _ready.gameObject :
                        menuOpen ? _resume.gameObject : _stop.gameObject);
            }

            if (inMission && depot.Phase != MissionPhase.Briefing)
            {
                _status.text = depot.Phase switch
                {
                    MissionPhase.Won => "EXTRACCIÓN CONFIRMADA · Equipo a salvo",
                    MissionPhase.Lost => "OPERACIÓN INTERRUMPIDA · " +
                        depot.FailureReason,
                    _ => $"BOTÍN  {depot.Deposited}/{depot.Required}   ·   " +
                        $"{depot.Seconds / 60:00}:{depot.Seconds % 60:00} · ALERTA {depot.AlarmLevel}"
                };
                if (depot.Phase == MissionPhase.Playing && player != null)
                {
                    var defense = player.GetComponent<NetworkReviveInteractor>();
                    _status.text += "\nQ DEFENSA " + defense.DefenseUses + "/3 · " + Mathf.CeilToInt(defense.DefenseCooldown) +
                        "s · REFUERZOS " + depot.ReinforcementCount;
                }
                if (depot.Phase == MissionPhase.Won)
                {
                    SaveCampaignReward(depot.Payout);
                    if (!string.IsNullOrEmpty(_resultNotice)) _status.text += "\n" + _resultNotice;
                }
                var carried = player == null ? null : NetworkLootItem.FindCarried(manager, player.OwnerClientId);
                UpdateFeedback(depot, carried);
                if (playing && !showActions)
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
                _hint.text = depot.Phase != MissionPhase.Playing ? "Cierra la sesión para volver al briefing." :
                    carried != null ? $"CARGA: {carried.DisplayName}\nE en terminal · G devuelve la carga" :
                    depot.Deposited == depot.Required ? (depot.IsBank ? "Entra en la zona del terminal y pulsa E para evacuar." :
                        "Reúne al equipo ante el terminal.\nMíralo y pulsa E para evacuar.") :
                    depot.IsBank ? GetBankHint(depot, aiming) :
                    depot.CurrentInstruction ?? "Recoge el botín y llévalo al terminal.";
                if (depot.Phase == MissionPhase.Playing)
                {
                    string intelPrompt = aiming ? _localMotor.GetComponent<NetworkLootInteractor>().IntelHint() : null;
                    if (intelPrompt != null) _hint.text = intelPrompt;
                    var health = player == null ? null : player.GetComponent<NetworkPlayerHealth>();
                    if (health != null && health.ReplicatedIncapacitated)
                    {
                        if (!health.LocalHealth.IsAlive) _hint.text = "Fuera de combate. Espera la extracción del equipo.";
                        else if (manager.SpawnManager.PlayerObjects.Count == 1)
                            _hint.text = health.SelfRecoveryAvailable ? "Mantén F para recuperarte (3s). Un uso por misión."
                                : "Sin recuperaciones disponibles.";
                        else _hint.text = "Derribado. Un compañero debe acercarse y mantener F.";
                    }
                    else if (health != null && health.ReviveProgress > 0f)
                        _hint.text = "Reanimando · " + health.ReviveProgress.ToString("0.0") + "/3s · Mantén F";
                    else _hint.text = "Mantén F junto a un aliado derribado para reanimarlo.\n" +
                        (depot.AlarmLevel == 3 ? "EVACUACIÓN DE EMERGENCIA · " + depot.EmergencyRemaining + "s" : _hint.text.Split('\n')[0]);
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

        private string GetBankHint(NetworkDepotMission mission, bool aiming)
        {
            var prompt = aiming ? _localMotor.GetComponent<NetworkLootInteractor>().BankHint() : null;
            return prompt ?? (!mission.AccessGranted ? "Conecta los cables del pasillo derecho: 2–4–1–3." :
                !mission.CamerasOffline ? "Activa los interruptores hasta obtener el estado 101." :
                !mission.VaultAvailable ? "Cámaras desconectadas. Acérquense a la bóveda y confirmen con E." :
                "Recoge el expediente y vuelve al terminal.");
        }

        private static RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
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
            return label;
        }

        private InputField Field(Transform parent, string name, Vector2 pos, Vector2 size, string placeholder)
        {
            var box = Box(parent, name, pos, size, new Color(.19f, .16f, .14f));
            var textPosition = new Vector2(10, -6);
            var textSize = size - new Vector2(20, 12);
            var guide = Label(box, "Placeholder", placeholder, textPosition, textSize, 20, Muted);
            var text = Label(box, "Text", "", textPosition, textSize, 20, Paper);
            text.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = guide;
            field.characterLimit = 24;
            return field;
        }

        private Button Button(Transform parent, string name, string caption, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var box = Box(parent, name, pos, size, new Color(.27f, .38f, .37f));
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = Amber;
            colors.selectedColor = Amber;
            colors.pressedColor = Muted;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                _feedback.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Latch), .26f);
                action();
            });
            var label = Label(box, "Label", caption, Vector2.zero, size, 20, Paper);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
    }
}
