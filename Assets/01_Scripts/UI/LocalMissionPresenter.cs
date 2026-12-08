using System.Collections.Generic;
using OperationHeist.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OperationHeist.UI
{
    /// <summary>Original runtime uGUI presentation for local contracts (AW2-style layered menus).</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(250)]
    public sealed class LocalMissionPresenter : MonoBehaviour
    {
        enum MenuLayer { None, Home, Campaign, Pause, Options, Results }

        const string SensitivityKey = "OH.MouseSensitivity";
        const string FovKey = "OH.FieldOfView";
        const string VolumeKey = "OH.MasterVolume";
        const string DisplayWidthKey = "OH.DisplayWidth";
        const string DisplayHeightKey = "OH.DisplayHeight";
        const string DisplayModeKey = "OH.DisplayMode";
        const float DisplayConfirmationSeconds = 15f;
        static readonly Color Ink = MissionHudStyle.Ink;
        static readonly Color Paper = MissionHudStyle.Paper;
        static readonly Color Muted = MissionHudStyle.Muted;
        static readonly Color Sage = MissionHudStyle.Sage;

        [SerializeField] LocalMission mission;
        HealthHudPresenter _healthHud;
        CampaignProgress _progress;
        CampaignReward _reward;
        System.Guid _attempt;
        bool _rewardSaved;
        CampaignRole _role = CampaignRole.Infiltrator;
        CampaignEquipment _equipment;
        bool _expert;
        LocalMission _subscribed;
        Canvas _canvas;
        GameObject _hud, _menu, _home, _board, _pause, _options, _results, _gameOver, _eventSystem, _titleCard;
        GameObject _menuBackdrop;
        Image _menuDim;
        RectTransform _routeCard;
        Text _routeName;
        Text _resultsTag, _resultsTitle, _resultsBody, _resultsReward, _resultsLink;
        Button _resultsPrimary, _resultsNext, _resultsMenu;
        AudioSource _menuAudio;
        InputActionAsset _uiActions;
        Font _font;
        Text _objective, _cargo, _clock, _alarmText, _status, _detection, _emergency;
        Text _title, _body, _primaryLabel, _phaseTag, _contract;
        Text _sensitivityText, _fovText, _volumeText, _missionNote, _wallet, _campaignLabel;
        Text _contextHint, _roleLabel, _difficultyLabel;
        Text _equipmentLabel, _purchaseLabel, _equipmentStatus;
        Text _resolutionLabel, _displayModeLabel, _optionsHelp, _optionsTitle, _optionsDifficulty, _displayCountdown;
        CanvasGroup _optionsContent;
        GameObject _displayConfirmation;
        Button _applyOptions, _revertDisplay;
        Text _titleCardChapter, _titleCardName;
        Text _bannerLabel, _holdLabel, _gameOverReason;
        Image _tipPlate, _alarmRule, _contextPlate, _detectionPlate, _bannerPlate;
        Image _holdTrack, _holdFill;
        Image _urgencyVignette;
        Image[] _tabUnderlines;
        Text[] _tabLabels;
        GameObject[] _optionPages;
        Vector2Int _displaySize;
        Button _primary, _restart, _coop, _campaignAction, _roleAction, _difficultyAction;
        Button _equipmentAction, _purchaseAction;
        Button _gameOverRestart, _gameOverMenu;
        readonly Button[] _contractButtons = new Button[CampaignContract.All.Count];
        Slider _sensitivity, _fov, _volume;
        MissionPhase? _lastPhase;
        Vector3 _tutorialOrigin;
        bool _tutorialMoved, _tutorialCrouched;
        float _titleCardUntil;
        float _savedTimeScale = 1f;
        bool _titleHoldActive;
        MenuLayer _layer = MenuLayer.None;
        MenuLayer _optionsReturn = MenuLayer.Home;
        int _optionsTab;
        (Vector2Int Size, FullScreenMode Mode) _pendingDisplay, _previousDisplay;
        bool _pendingExpert, _closeAfterConfirmation;
        float _displayConfirmationUntil;
        static readonly Vector2Int[] CommonDisplaySizes = { new(1280, 720), new(1600, 900), new(1920, 1080) };
        static readonly string[] OptionTabNames = { "JUGABILIDAD", "CONTROLES", "GRÁFICOS", "AUDIO" };
        readonly System.Collections.Generic.List<Selectable> _navigation = new();

        public void Configure(LocalMission value)
        {
            Unsubscribe();
            mission = value;
            _lastPhase = null;
            if (isActiveAndEnabled) Subscribe();
            ApplySettings();
            Refresh();
        }

        void Awake()
        {
            _font = MissionHudStyle.ResolveFont();
            _healthHud = GetComponent<HealthHudPresenter>();
            _progress = CampaignProgress.OpenLocal();
            _pendingDisplay = _previousDisplay = CurrentDisplay();
            BuildUi();
            EnsureEventSystem();
            ApplySettings();
        }

        void Start()
        {
            if (mission == null) mission = FindFirstObjectByType<LocalMission>();
            if (mission != null && mission.Player != null) _tutorialOrigin = mission.Player.transform.position;
            Subscribe();
            ApplySettings();
            Refresh();
        }

        void OnEnable() { Subscribe(); if (_canvas != null) _canvas.enabled = true; }
        void OnDisable()
        {
            if (_displayConfirmation != null && _displayConfirmation.activeSelf) RevertDisplay();
            Unsubscribe();
            if (mission != null) mission.UiBlocksPause = false;
            if (_canvas != null) _canvas.enabled = false;
            PlayerPrefs.Save();
        }

        void OnDestroy()
        {
            if (_titleHoldActive)
            {
                Time.timeScale = _savedTimeScale <= 0f ? 1f : _savedTimeScale;
                mission?.SetPresentationHold(false);
                _titleHoldActive = false;
            }
            if (mission != null) mission.UiBlocksPause = false;
            Unsubscribe();
            if (_canvas != null) Destroy(_canvas.gameObject);
            if (_eventSystem != null) Destroy(_eventSystem);
            if (_uiActions != null) { _uiActions.Disable(); Destroy(_uiActions); }
        }

        void LateUpdate()
        {
            if (_titleHoldActive && Time.unscaledTime >= _titleCardUntil)
                EndTitleCard();
            UpdateDisplayConfirmation();
            HandleMenuInput();
            Refresh();
            if (mission == null || mission.Phase == MissionPhase.Playing || EventSystem.current == null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            int index = _navigation.FindIndex(item => item != null && item.gameObject == selected);
            int direction = keyboard.shiftKey.isPressed ? -1 : 1;
            for (int i = 0; i < _navigation.Count; i++)
            {
                index = (index + direction + _navigation.Count) % _navigation.Count;
                var next = _navigation[index];
                if (next != null && next.isActiveAndEnabled && next.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(next.gameObject);
                    break;
                }
            }
        }

        void HandleMenuInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || mission == null) return;

            bool blocks = _layer == MenuLayer.Options
                || (_layer == MenuLayer.Campaign && mission.Phase == MissionPhase.Briefing)
                || (_layer == MenuLayer.Home && mission.Phase == MissionPhase.Briefing);
            mission.UiBlocksPause = blocks && mission.Phase != MissionPhase.Playing;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_layer == MenuLayer.Options)
                {
                    if (_displayConfirmation.activeSelf) RevertDisplay();
                    else CloseOptions();
                    return;
                }
                if (_layer == MenuLayer.Campaign && mission.Phase == MissionPhase.Briefing)
                {
                    ShowLayer(MenuLayer.Home);
                    return;
                }
            }

            if (_layer != MenuLayer.Options || _displayConfirmation.activeSelf) return;
            if (keyboard.qKey.wasPressedThisFrame) SetOptionsTab((_optionsTab + OptionTabNames.Length - 1) % OptionTabNames.Length);
            if (keyboard.eKey.wasPressedThisFrame) SetOptionsTab((_optionsTab + 1) % OptionTabNames.Length);
        }

        void Subscribe()
        {
            if (mission == null || _subscribed == mission) return;
            Unsubscribe();
            _subscribed = mission;
            _subscribed.Changed += Refresh;
        }

        void Unsubscribe()
        {
            if (_subscribed != null) _subscribed.Changed -= Refresh;
            _subscribed = null;
        }

        void BuildUi()
        {
            var root = new GameObject("LocalMissionHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            BuildMissionHud(root.transform);
            BuildTitleCard(root.transform);

            _menu = Box("MissionMenu", root.transform, Vector2.zero, Vector2.zero, Color.clear, new Vector2(.5f, .5f)).gameObject;
            Stretch(_menu.GetComponent<RectTransform>());
            BuildMenuAtmosphere(_menu.transform);
            BuildGameOver(_menu.transform);
            BuildHomeMenu(_menu.transform);
            BuildPauseMenu(_menu.transform);
            BuildCampaignBoard(_menu.transform);
            BuildResultsMenu(_menu.transform);
            BuildOptionsMenu(_menu.transform);
            ApplyMenuChrome(MenuLayer.Home);
        }

        void BuildMenuAtmosphere(Transform parent)
        {
            var desk = MissionHudStyle.MenuDeskTexture();
            var backdrop = Rect("MenuBackdrop", parent);
            Stretch(backdrop);
            backdrop.SetAsFirstSibling();
            var cover = Rect("DeskCover", backdrop);
            Stretch(cover);
            var raw = cover.gameObject.AddComponent<RawImage>();
            raw.texture = desk;
            raw.color = desk != null ? Color.white : Color.black;
            raw.raycastTarget = false;
            if (desk != null)
            {
                var fitter = cover.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = desk.width / (float)Mathf.Max(1, desk.height);
            }

            _menuBackdrop = backdrop.gameObject;

            var dim = Box("MenuDim", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .18f), MissionHudStyle.Center);
            Stretch(dim);
            dim.SetSiblingIndex(1);
            _menuDim = dim.GetComponent<Image>();
            _menuDim.raycastTarget = false;

            var vignette = Box("MenuVignette", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .62f), MissionHudStyle.Center);
            Stretch(vignette);
            vignette.SetSiblingIndex(2);
            var vig = vignette.GetComponent<Image>();
            vig.sprite = MissionHudStyle.VignetteSprite();
            vig.raycastTarget = false;
        }

        void ApplyMenuChrome(MenuLayer layer)
        {
            bool desk = layer == MenuLayer.Home || layer == MenuLayer.Campaign;
            if (_menuBackdrop != null) _menuBackdrop.SetActive(desk);
            var vignette = _menu != null ? _menu.transform.Find("MenuVignette") : null;
            if (vignette != null) vignette.gameObject.SetActive(desk);
            if (_menuDim == null) return;
            _menuDim.color = layer switch
            {
                MenuLayer.Home => new Color(0f, 0f, 0f, .12f),
                MenuLayer.Campaign => new Color(0f, 0f, 0f, .62f),
                MenuLayer.Pause => new Color(0f, 0f, 0f, .58f),
                MenuLayer.Results => new Color(0f, 0f, 0f, .72f),
                MenuLayer.Options => new Color(0f, 0f, 0f, 0f),
                _ => new Color(0f, 0f, 0f, 0f)
            };
        }

        void BuildHomeMenu(Transform parent)
        {
            var home = Box("MainMenu", parent, Vector2.zero, Vector2.zero, Color.clear, MissionHudStyle.Center);
            Stretch(home);
            _home = home.gameObject;

            // Lower-third centered stack, matching the cinematic desk framing.
            float y = -640f;
            SoftTypoButton(home, "OpenCampaign", "CAMPAÑA", new Vector2(0, y), new Vector2(560, 52), 40,
                () => ShowLayer(MenuLayer.Campaign));
            y -= 58f;
            SoftTypoButton(home, "QuickPractice", "PRÁCTICA RÁPIDA", new Vector2(0, y), new Vector2(560, 44), 26,
                () => { ShowLayer(MenuLayer.Campaign); OnPrimary(); });
            y -= 54f;
            SoftTypoButton(home, "OpenOptions", "OPCIONES", new Vector2(0, y), new Vector2(560, 44), 26,
                OpenOptionsFromCurrent);
            y -= 54f;
            SoftTypoButton(home, "Quit", "SALIR", new Vector2(0, y), new Vector2(560, 44), 26, Quit);
        }

        void BuildPauseMenu(Transform parent)
        {
            var pause = Box("PauseMenu", parent, Vector2.zero, Vector2.zero, Color.clear, MissionHudStyle.Center);
            Stretch(pause);
            _pause = pause.gameObject;

            float x = 120f;
            float y = -280f;
            TypoButton(pause, "Resume", "REANUDAR", new Vector2(x, y), new Vector2(640, 64), 48,
                () => { PlayerPrefs.Save(); mission?.TogglePause(); }, TextAnchor.MiddleLeft);
            y -= 78f;
            TypoButton(pause, "PauseOptions", "OPCIONES", new Vector2(x, y), new Vector2(640, 56), 40,
                OpenOptionsFromCurrent, TextAnchor.MiddleLeft);
            y -= 100f;
            TypoButton(pause, "Restart", "REINICIAR CAPÍTULO", new Vector2(x, y), new Vector2(480, 40), 22,
                () => { PlayerPrefs.Save(); mission?.RestartMission(); }, TextAnchor.MiddleLeft);
            y -= 46f;
            TypoButton(pause, "ExitMenu", "VOLVER AL MENÚ", new Vector2(x, y), new Vector2(480, 40), 22,
                () =>
                {
                    PlayerPrefs.Save();
                    SceneManager.LoadScene(CampaignContract.Depot.Scene);
                }, TextAnchor.MiddleLeft);
        }

        void BuildCampaignBoard(Transform parent)
        {
            var board = Box("OperationsBoard", parent, Vector2.zero, Vector2.zero, Color.clear, MissionHudStyle.Center);
            Stretch(board);
            _board = board.gameObject;

            var rail = Box("DossierIndex", board, new Vector2(72, 0), new Vector2(420, 1080), Color.clear, new Vector2(0, 1));
            MissionHudStyle.KeyBadge(rail, "ESC", new Vector2(0, 1), new Vector2(0, -48), 26f);
            Label(rail, "BrandIndex", "CAMPAÑA", new Vector2(48, -48), new Vector2(300, 28), 20, Paper);
            var brand = Label(rail, "Brand", "OPERATION HEIST", new Vector2(0, -100), new Vector2(400, 40), 28, Sage);
            brand.fontStyle = FontStyle.Bold;
            Label(rail, "IndexTitle", "CONTRATOS", new Vector2(0, -176), new Vector2(300, 22), 14, Muted);
            foreach (var contract in CampaignContract.All)
            {
                var button = SoftActionButton(rail, "Contract" + contract.Number, "",
                    new Vector2(0, -214 - (contract.Number - 1) * 56), new Vector2(400, 48),
                    () => OpenContract(contract), TextAnchor.MiddleLeft, 22);
                _contractButtons[contract.Number - 1] = button;
            }

            _wallet = Label(rail, "Profile", "", new Vector2(0, -520), new Vector2(380, 48), 18, Sage);
            Label(rail, "LoadoutTitle", "EQUIPO", new Vector2(0, -588), new Vector2(200, 20), 13, Muted);
            _equipmentAction = SoftActionButton(rail, "Equipment", "", new Vector2(0, -616), new Vector2(400, 36),
                CycleEquipment, TextAnchor.MiddleLeft, 17);
            _equipmentLabel = _equipmentAction.GetComponentInChildren<Text>();
            _equipmentStatus = Label(rail, "EquipmentStatus", "", new Vector2(0, -658), new Vector2(380, 24), 15, Muted);
            _purchaseAction = SoftActionButton(rail, "Purchase", "", new Vector2(0, -690), new Vector2(400, 34),
                PurchaseEquipment, TextAnchor.MiddleLeft, 16);
            _purchaseLabel = _purchaseAction.GetComponentInChildren<Text>();
            SoftActionButton(rail, "BackHome", "‹  MENÚ PRINCIPAL", new Vector2(0, -920), new Vector2(360, 40),
                () => ShowLayer(MenuLayer.Home), TextAnchor.MiddleLeft, 18);

            var sheet = Box("ContractDossier", board, new Vector2(560, 0), new Vector2(1240, 1080), Color.clear, new Vector2(0, 1));
            Box("ColumnRule", sheet, new Vector2(0, -120), new Vector2(1, 720), new Color(1f, 1f, 1f, .18f), new Vector2(0, 1));
            _phaseTag = Label(sheet, "Phase", "", new Vector2(48, -56), new Vector2(900, 28), 16, Sage);
            _title = Label(sheet, "Title", "", new Vector2(48, -100), new Vector2(1100, 78), 56, Paper);
            _title.fontStyle = FontStyle.Bold;
            SoftGlow(_title);
            _body = Label(sheet, "Description", "", new Vector2(48, -196), new Vector2(620, 150), 22, MissionHudStyle.PaperDim);
            BuildRouteCard(sheet);
            _body.lineSpacing = 1.28f;
            _missionNote = Label(sheet, "MissionNote", "", new Vector2(48, -380), new Vector2(620, 72), 17, Muted);
            _missionNote.lineSpacing = 1.2f;
            _roleAction = SoftActionButton(sheet, "ChangeRole", "", new Vector2(720, -380), new Vector2(420, 44),
                CycleRole, TextAnchor.MiddleLeft, 20);
            _roleLabel = _roleAction.GetComponentInChildren<Text>();
            _difficultyAction = SoftActionButton(sheet, "ChangeDifficulty", "", new Vector2(720, -436), new Vector2(420, 40),
                ToggleDifficulty, TextAnchor.MiddleLeft, 18);
            _difficultyLabel = _difficultyAction.GetComponentInChildren<Text>();
            Box("ActionsRule", sheet, new Vector2(48, -520), new Vector2(1040, 1), new Color(1f, 1f, 1f, .2f), new Vector2(0, 1));
            _campaignAction = SoftActionButton(sheet, "CampaignAction", "", new Vector2(48, -560), new Vector2(360, 52),
                OnCampaignAction, TextAnchor.MiddleLeft, 26);
            _campaignLabel = _campaignAction.GetComponentInChildren<Text>();
            SoftGlow(_campaignLabel);
            _primary = SoftActionButton(sheet, "PrimaryAction", "PRÁCTICA", new Vector2(430, -560), new Vector2(260, 52),
                OnPrimary, TextAnchor.MiddleLeft, 22);
            _primaryLabel = _primary.GetComponentInChildren<Text>();
            _restart = SoftActionButton(sheet, "Restart", "REINICIAR", new Vector2(720, -560), new Vector2(260, 52),
                () => { PlayerPrefs.Save(); mission?.RestartMission(); }, TextAnchor.MiddleLeft, 22);
            _coop = SoftActionButton(sheet, "Coop", "COOPERATIVO", new Vector2(720, -560), new Vector2(280, 52),
                () => SceneManager.LoadScene(CurrentContract.CoopScene), TextAnchor.MiddleLeft, 22);
            SoftActionButton(sheet, "BoardOptions", "OPCIONES", new Vector2(48, -640), new Vector2(220, 40),
                OpenOptionsFromCurrent, TextAnchor.MiddleLeft, 18);
            Label(sheet, "MenuHint", "ESC  ·  MENÚ    TAB  ·  NAVEGAR", new Vector2(48, -940), new Vector2(520, 24), 14, Muted);
        }

        void BuildResultsMenu(Transform parent)
        {
            var root = Box("ResultsMenu", parent, Vector2.zero, Vector2.zero, Color.clear, MissionHudStyle.Center);
            Stretch(root);
            _results = root.gameObject;

            _resultsTag = Label(root, "Tag", "CONTRATO COMPLETADO", new Vector2(120, -210), new Vector2(900, 32), 20, Sage);
            _resultsTag.alignment = TextAnchor.MiddleLeft;
            _resultsTitle = Label(root, "Title", "EXTRACCIÓN CONFIRMADA", new Vector2(120, -260), new Vector2(1200, 72), 52, Paper);
            _resultsTitle.fontStyle = FontStyle.Bold;
            _resultsTitle.alignment = TextAnchor.MiddleLeft;
            _resultsBody = Label(root, "Body", "", new Vector2(120, -360), new Vector2(900, 100), 22, MissionHudStyle.PaperDim);
            _resultsBody.alignment = TextAnchor.UpperLeft;
            _resultsBody.lineSpacing = 1.25f;
            _resultsReward = Label(root, "Reward", "", new Vector2(120, -480), new Vector2(700, 36), 24, Sage);
            _resultsReward.alignment = TextAnchor.MiddleLeft;
            _resultsLink = Label(root, "Link", "", new Vector2(120, -530), new Vector2(900, 48), 20, Muted);
            _resultsLink.alignment = TextAnchor.UpperLeft;

            _resultsNext = TypoButton(root, "NextContract", "SIGUIENTE CONTRATO", new Vector2(120, -620), new Vector2(480, 52), 28,
                OnCampaignAction, TextAnchor.MiddleLeft);
            _resultsPrimary = TypoButton(root, "BackBriefing", "VOLVER AL BRIEFING", new Vector2(120, -690), new Vector2(480, 44), 22,
                () => { PlayerPrefs.Save(); mission?.RestartMission(); }, TextAnchor.MiddleLeft);
            _resultsMenu = TypoButton(root, "ResultsHome", "MENÚ PRINCIPAL", new Vector2(120, -750), new Vector2(420, 40), 20,
                () =>
                {
                    PlayerPrefs.Save();
                    SceneManager.LoadScene(CampaignContract.Depot.Scene);
                }, TextAnchor.MiddleLeft);
            _results.SetActive(false);
        }

        void BuildOptionsMenu(Transform parent)
        {
            var options = Box("OptionsMenu", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .82f), MissionHudStyle.Center);
            Stretch(options);
            _options = options.gameObject;
            var content = Rect("OptionsContent", options);
            Stretch(content);
            _optionsContent = content.gameObject.AddComponent<CanvasGroup>();

            MissionHudStyle.KeyBadge(content, "ESC", new Vector2(0, 1), new Vector2(64, -48), 26f);
            _optionsTitle = Label(content, "OptionsTitle", "OPCIONES", new Vector2(108, -48), new Vector2(280, 32), 22, Paper);

            var tabs = Box("Tabs", content, new Vector2(0, -48), new Vector2(980, 40), Color.clear, new Vector2(.5f, 1f));
            MissionHudStyle.KeyBadge(tabs, "Q", new Vector2(0, 1), new Vector2(0, 0), 24f);
            MissionHudStyle.KeyBadge(tabs, "E", new Vector2(1, 1), new Vector2(0, 0), 24f);
            _tabLabels = new Text[OptionTabNames.Length];
            _tabUnderlines = new Image[OptionTabNames.Length];
            float tabWidth = 180f;
            float startX = 48f;
            for (int i = 0; i < OptionTabNames.Length; i++)
            {
                int tab = i;
                var btn = ActionButton(tabs, "Tab" + i, OptionTabNames[i], new Vector2(startX + i * tabWidth, 0),
                    new Vector2(tabWidth - 12f, 36), Color.clear, () => SetOptionsTab(tab));
                var label = btn.GetComponentInChildren<Text>();
                label.fontSize = 18;
                label.alignment = TextAnchor.MiddleCenter;
                _tabLabels[i] = label;
                var line = Box("Underline" + i, tabs, new Vector2(startX + i * tabWidth + 24f, -34),
                    new Vector2(tabWidth - 60f, 2), Paper, new Vector2(0, 1));
                _tabUnderlines[i] = line.GetComponent<Image>();
            }

            var sheet = Box("OptionsSheet", content, new Vector2(0, -120), new Vector2(1480, 780), Color.clear, new Vector2(.5f, 1f));
            Box("HelpRule", sheet, new Vector2(920, -20), new Vector2(1, 640), MissionHudStyle.Line, new Vector2(0, 1));
            _optionsHelp = Label(sheet, "Help", "", new Vector2(960, -40), new Vector2(480, 420), 22, MissionHudStyle.PaperDim);
            _optionsHelp.alignment = TextAnchor.UpperLeft;
            _optionsHelp.lineSpacing = 1.25f;
            _optionsHelp.horizontalOverflow = HorizontalWrapMode.Wrap;

            _optionPages = new GameObject[OptionTabNames.Length];
            _optionPages[0] = BuildGameplayPage(sheet);
            _optionPages[1] = BuildControlsPage(sheet);
            _optionPages[2] = BuildGraphicsPage(sheet);
            _optionPages[3] = BuildAudioPage(sheet);

            var footer = Box("OptionsActions", content, new Vector2(0, 86), new Vector2(600, 52), Color.clear, new Vector2(.5f, 0f));
            SoftActionButton(footer, "CancelOptions", "CANCELAR", Vector2.zero, new Vector2(185, 52),
                CloseOptions, TextAnchor.MiddleCenter, 22);
            _applyOptions = SoftActionButton(footer, "ApplyOptions", "APLICAR", new Vector2(207, 0), new Vector2(185, 52),
                () => SubmitOptions(false), TextAnchor.MiddleCenter, 22);
            SoftActionButton(footer, "AcceptOptions", "ACEPTAR", new Vector2(414, 0), new Vector2(185, 52),
                () => SubmitOptions(true), TextAnchor.MiddleCenter, 22);
            BuildDisplayConfirmation(options);
            SetOptionsTab(0);
            _options.SetActive(false);
        }

        GameObject BuildGameplayPage(Transform sheet)
        {
            var page = Box("PageGameplay", sheet, Vector2.zero, new Vector2(900, 700), Color.clear, new Vector2(0, 1)).gameObject;
            SectionHeader(page.transform, "GENERAL", new Vector2(48, -24));
            OptionRow(page.transform, "DifficultyRow", new Vector2(48, -80), "DIFICULTAD", () =>
            {
                _pendingExpert = !_pendingExpert;
                RefreshPendingOptions();
                RefreshOptionsHelp("Dificultad",
                    _pendingExpert
                        ? "Experto aumenta la detección y reduce el reloj a cambio de mayor recompensa."
                        : "Estándar mantiene el ritmo base del contrato.");
            }, out _optionsDifficulty);
            var tip = Label(page.transform, "GameplayTip",
                "Los consejos de depósito aparecen solo en el primer contrato.\nRol y equipo se eligen en la pantalla de campaña.",
                new Vector2(48, -180), new Vector2(820, 120), 20, Muted);
            tip.alignment = TextAnchor.UpperLeft;
            tip.lineSpacing = 1.2f;
            return page;
        }

        GameObject BuildControlsPage(Transform sheet)
        {
            var page = Box("PageControls", sheet, Vector2.zero, new Vector2(900, 700), Color.clear, new Vector2(0, 1)).gameObject;
            SectionHeader(page.transform, "RATÓN Y TECLADO", new Vector2(48, -24));
            _sensitivity = Setting(page.transform, "Sensitivity", new Vector2(48, -90), "SENSIBILIDAD", .03f, .5f,
                SavedSensitivity, out _sensitivityText);
            _sensitivity.onValueChanged.AddListener(_ =>
            {
                RefreshPendingOptions();
                RefreshOptionsHelp("Sensibilidad", "Ajusta la velocidad de la cámara con el ratón. Valores bajos ayudan en pasillos estrechos.");
            });
            Label(page.transform, "ControlsHint",
                "WASD mover  ·  Ratón mirar  ·  Ctrl agachar\nE usar  ·  Mantén E recoger / soltar  ·  Q defensa  ·  Esc pausar",
                new Vector2(48, -220), new Vector2(820, 90), 18, Muted).alignment = TextAnchor.UpperLeft;
            return page;
        }

        GameObject BuildGraphicsPage(Transform sheet)
        {
            var page = Box("PageGraphics", sheet, Vector2.zero, new Vector2(900, 700), Color.clear, new Vector2(0, 1)).gameObject;
            SectionHeader(page.transform, "PANTALLA", new Vector2(48, -24));
            var mode = OptionRow(page.transform, "DisplayMode", new Vector2(48, -80), "MODO DE PANTALLA", CycleDisplayMode, out _displayModeLabel);
            var resolution = OptionRow(page.transform, "Resolution", new Vector2(48, -150), "RESOLUCIÓN", CycleResolution, out _resolutionLabel);
            mode.interactable = resolution.interactable = !Application.isEditor;
            SectionHeader(page.transform, "CÁMARA", new Vector2(48, -240));
            _fov = Setting(page.transform, "FieldOfView", new Vector2(48, -310), "CAMPO DE VISIÓN", 60f, 100f,
                SavedFov, out _fovText);
            _fov.onValueChanged.AddListener(_ =>
            {
                RefreshPendingOptions();
                RefreshOptionsHelp("Campo de visión", "Amplía o reduce lo que ves delante. Valores altos pueden marear en espacios cerrados.");
            });
            return page;
        }

        GameObject BuildAudioPage(Transform sheet)
        {
            var page = Box("PageAudio", sheet, Vector2.zero, new Vector2(900, 700), Color.clear, new Vector2(0, 1)).gameObject;
            SectionHeader(page.transform, "MEZCLA", new Vector2(48, -24));
            _volume = Setting(page.transform, "MasterVolume", new Vector2(48, -90), "VOLUMEN", 0f, 1f,
                SavedVolume, out _volumeText);
            _volume.onValueChanged.AddListener(_ =>
            {
                RefreshPendingOptions();
                RefreshOptionsHelp("Volumen", "Controla el volumen maestro de interfaz, ambiente y Foley del contrato.");
            });
            return page;
        }

        void BuildDisplayConfirmation(Transform parent)
        {
            var shade = Box("DisplayConfirmation", parent, Vector2.zero, Vector2.zero, MissionHudStyle.Overlay, MissionHudStyle.Center);
            Stretch(shade);
            _displayConfirmation = shade.gameObject;
            var card = Box("ConfirmCard", shade, new Vector2(0, 150), new Vector2(700, 300), Ink, MissionHudStyle.Center);
            Label(card, "Title", "¿MANTENER LOS AJUSTES DE PANTALLA?", new Vector2(36, -36), new Vector2(628, 44), 28, Paper);
            _displayCountdown = Label(card, "Countdown", "", new Vector2(36, -104), new Vector2(628, 80), 22, Paper);
            _revertDisplay = SoftActionButton(card, "RevertDisplay", "REVERTIR", new Vector2(36, -214), new Vector2(296, 52),
                RevertDisplay, TextAnchor.MiddleCenter, 22);
            SoftActionButton(card, "KeepDisplay", "MANTENER", new Vector2(368, -214), new Vector2(296, 52),
                KeepDisplay, TextAnchor.MiddleCenter, 22);
            _displayConfirmation.SetActive(false);
        }

        void BuildMissionHud(Transform parent)
        {
            var hud = Rect("MissionHUD", parent);
            Stretch(hud);
            _hud = hud.gameObject;

            _contract = MissionHudStyle.Label(hud, "Contract", _font, MissionHudStyle.TopLeft, new Vector2(40, -36),
                new Vector2(720, 28), 18, MissionHudStyle.Sage, TextAnchor.MiddleLeft);
            _objective = MissionHudStyle.Label(hud, "Objective", _font, MissionHudStyle.TopLeft, new Vector2(40, -64),
                new Vector2(720, 56), 20, MissionHudStyle.PaperDim, TextAnchor.UpperLeft);
            _cargo = MissionHudStyle.Label(hud, "Cargo", _font, MissionHudStyle.BottomLeft, new Vector2(40, 92),
                new Vector2(900, 26), 17, MissionHudStyle.Muted, TextAnchor.MiddleLeft);

            _clock = MissionHudStyle.Label(hud, "Clock", _font, MissionHudStyle.TopRight, new Vector2(-40, -30),
                new Vector2(340, 44), 36, MissionHudStyle.Paper, TextAnchor.MiddleRight);
            _alarmText = MissionHudStyle.Label(hud, "Alarm", _font, MissionHudStyle.TopRight, new Vector2(-40, -74),
                new Vector2(340, 24), 16, MissionHudStyle.Muted, TextAnchor.MiddleRight);
            _alarmRule = Box("AlarmRule", hud, new Vector2(-40, -68), new Vector2(120, 1),
                MissionHudStyle.Line, MissionHudStyle.TopRight).GetComponent<Image>();

            _urgencyVignette = MissionHudStyle.Plate(hud, "UrgencyVignette", MissionHudStyle.Center,
                Vector2.zero, new Vector2(1920, 1080), Color.clear);
            var urg = _urgencyVignette.rectTransform;
            urg.anchorMin = Vector2.zero; urg.anchorMax = Vector2.one;
            urg.offsetMin = urg.offsetMax = Vector2.zero;
            _urgencyVignette.sprite = MissionHudStyle.VignetteSprite();

            _tipPlate = MissionHudStyle.SoftPlate(hud, "TipPlate", MissionHudStyle.BottomCenter,
                new Vector2(0, 118), new Vector2(720, 44), MissionHudStyle.PanelSoft);
            _status = MissionHudStyle.Label(_tipPlate.transform, "MissionStatus", _font, MissionHudStyle.Center,
                new Vector2(0, 6), new Vector2(690, 28), 17, MissionHudStyle.Paper, TextAnchor.MiddleCenter);

            _holdTrack = MissionHudStyle.Plate(_tipPlate.transform, "HoldTrack", MissionHudStyle.BottomCenter,
                new Vector2(0, 8), new Vector2(220, 5), new Color(1f, 1f, 1f, .18f));
            _holdFill = MissionHudStyle.Plate(_holdTrack.transform, "HoldFill", MissionHudStyle.TopLeft,
                Vector2.zero, new Vector2(0, 5), MissionHudStyle.Paper);
            _holdLabel = MissionHudStyle.Label(_tipPlate.transform, "HoldLabel", _font, MissionHudStyle.Center,
                new Vector2(0, -10), new Vector2(300, 20), 14, MissionHudStyle.Muted, TextAnchor.MiddleCenter,
                "MANTÉN F");
            _holdTrack.gameObject.SetActive(false);
            _holdLabel.gameObject.SetActive(false);

            _contextPlate = MissionHudStyle.SoftPlate(hud, "ContextPlate", MissionHudStyle.BottomCenter,
                new Vector2(0, 168), new Vector2(640, 36), MissionHudStyle.PanelSoft);
            _contextHint = MissionHudStyle.Label(_contextPlate.transform, "ContextHint", _font, MissionHudStyle.Center,
                Vector2.zero, new Vector2(610, 32), 16, MissionHudStyle.Paper, TextAnchor.MiddleCenter);
            _contextPlate.gameObject.SetActive(false);

            _detectionPlate = MissionHudStyle.SoftPlate(hud, "DetectionPlate", MissionHudStyle.TopCenter,
                new Vector2(0, -110), new Vector2(520, 40), new Color(.18f, .05f, .05f, .82f));
            _detection = MissionHudStyle.Label(_detectionPlate.transform, "Detection", _font, MissionHudStyle.Center,
                Vector2.zero, new Vector2(500, 36), 18, MissionHudStyle.Danger, TextAnchor.MiddleCenter,
                "DETECTADO  ·  BUSCA COBERTURA");
            _detectionPlate.gameObject.SetActive(false);

            _bannerPlate = MissionHudStyle.SoftPlate(hud, "BannerPlate", MissionHudStyle.TopCenter,
                new Vector2(0, -168), new Vector2(560, 40), new Color(.14f, .08f, .04f, .82f));
            _bannerLabel = MissionHudStyle.Label(_bannerPlate.transform, "Banner", _font, MissionHudStyle.Center,
                Vector2.zero, new Vector2(540, 36), 18, MissionHudStyle.Paper, TextAnchor.MiddleCenter);
            _bannerPlate.gameObject.SetActive(false);

            _emergency = MissionHudStyle.Label(hud, "Emergency", _font, MissionHudStyle.TopLeft, new Vector2(40, -88),
                new Vector2(520, 28), 18, MissionHudStyle.Danger, TextAnchor.MiddleLeft);
            _emergency.enabled = false;
            _tipPlate.gameObject.SetActive(false);
        }

        void BuildTitleCard(Transform parent)
        {
            var card = Box("TitleCard", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .55f), MissionHudStyle.Center);
            Stretch(card);
            _titleCard = card.gameObject;
            _titleCardChapter = MissionHudStyle.Label(card, "Chapter", _font, MissionHudStyle.Center,
                new Vector2(0, 78), new Vector2(900, 36), 22, MissionHudStyle.Sage, TextAnchor.MiddleCenter);
            _titleCardName = MissionHudStyle.Label(card, "Name", _font, MissionHudStyle.Center,
                new Vector2(0, -8), new Vector2(1200, 120), 96, MissionHudStyle.Sage, TextAnchor.MiddleCenter);
            _titleCardName.fontStyle = FontStyle.Bold;
            _titleCard.SetActive(false);
        }

        void BuildGameOver(Transform parent)
        {
            var root = Box("GameOver", parent, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, .82f), MissionHudStyle.Center);
            Stretch(root);
            _gameOver = root.gameObject;
            var tag = Label(root, "Tag", "GAME OVER", new Vector2(120, -210), new Vector2(800, 36), 22, MissionHudStyle.Danger);
            tag.alignment = TextAnchor.MiddleLeft;
            var title = Label(root, "FailTitle", "OPERACIÓN FALLIDA", new Vector2(120, -260), new Vector2(1100, 90), 64, MissionHudStyle.Danger);
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleLeft;
            _gameOverReason = Label(root, "Reason", "", new Vector2(120, -360), new Vector2(900, 80), 22, MissionHudStyle.PaperDim);
            _gameOverReason.alignment = TextAnchor.UpperLeft;
            _gameOverRestart = ActionButton(root, "RestartChapter", "REINICIAR CAPÍTULO", new Vector2(120, -480),
                new Vector2(420, 52), Color.clear, () => { PlayerPrefs.Save(); mission?.RestartMission(); });
            _gameOverMenu = ActionButton(root, "MainMenu", "VOLVER AL MENÚ", new Vector2(120, -548),
                new Vector2(420, 52), Color.clear, () =>
                {
                    PlayerPrefs.Save();
                    SceneManager.LoadScene(CampaignContract.Depot.Scene);
                });
            Label(root, "Hint", "ENTER  ·  ELEGIR    ESC  ·  MENÚ", new Vector2(120, -640), new Vector2(600, 28), 16, Muted);
            _gameOver.SetActive(false);
        }

        void BuildRouteCard(Transform sheet)
        {
            var topLeft = new Vector2(0, 1);
            _routeCard = Box("RouteCard", sheet, new Vector2(720, -170), new Vector2(360, 180),
                new Color(0f, 0f, 0f, .42f), topLeft);
            Label(_routeCard, "RouteCardTitle", "PASO LATERAL · REGISTRO OPCIONAL", new Vector2(18, -12),
                new Vector2(340, 24), 16, Paper);
            var drawing = Box("RouteDrawing", _routeCard, new Vector2(18, -42), new Vector2(344, 112), Ink, topLeft);
            for (int x = 17; x < 344; x += 22)
                Box("GridX", drawing, new Vector2(x, 0), new Vector2(1, 112), MissionHudStyle.Line, topLeft);
            for (int y = 13; y < 112; y += 22)
                Box("GridY", drawing, new Vector2(0, -y), new Vector2(344, 1), MissionHudStyle.Line, topLeft);

            Box("MainAccess", drawing, new Vector2(45, -55), new Vector2(250, 2), Muted, topLeft);
            var serviceRoute = Rect("ServiceAccess", drawing);
            serviceRoute.anchorMin = serviceRoute.anchorMax = serviceRoute.pivot = new Vector2(.5f, .5f);
            serviceRoute.anchoredPosition = Vector2.zero;
            serviceRoute.sizeDelta = new Vector2(344, 112);
            Box("ServiceLink", serviceRoute, new Vector2(78, -28), new Vector2(188, 2), Sage, topLeft);
            Box("ServiceEntry", serviceRoute, new Vector2(78, -28), new Vector2(2, 28), Sage, topLeft);
            Box("ServiceReturn", serviceRoute, new Vector2(264, -28), new Vector2(2, 28), Sage, topLeft);
            Box("EntryMarker", drawing, new Vector2(38, -51), new Vector2(10, 10), Paper, topLeft);
            Box("InteriorMarker", drawing, new Vector2(292, -51), new Vector2(10, 10), Sage, topLeft);
            Label(drawing, "EntryLabel", "ENTRADA", new Vector2(14, -72), new Vector2(99, 22), 14, Paper);
            Label(drawing, "InteriorLabel", "INTERIOR", new Vector2(258, -72), new Vector2(80, 22), 14, Sage);
            _routeName = Label(_routeCard, "RouteName", "", new Vector2(18, -168), new Vector2(340, 24), 17, Sage);
        }

        CampaignContract CurrentContract => CampaignContract.ForScene(mission.gameObject.scene.name) ??
            (mission.IsBankContract ? CampaignContract.Bank : CampaignContract.Depot);

        void ShowLayer(MenuLayer layer)
        {
            bool changed = _layer != layer;
            _layer = layer;
            if (_home != null) _home.SetActive(layer == MenuLayer.Home);
            if (_board != null) _board.SetActive(layer == MenuLayer.Campaign);
            if (_pause != null) _pause.SetActive(layer == MenuLayer.Pause);
            if (_options != null) _options.SetActive(layer == MenuLayer.Options);
            if (_results != null) _results.SetActive(layer == MenuLayer.Results);
            ApplyMenuChrome(layer);
            if (mission != null)
                mission.UiBlocksPause = layer == MenuLayer.Options
                    || (layer == MenuLayer.Campaign && mission.Phase == MissionPhase.Briefing)
                    || (layer == MenuLayer.Home && mission.Phase == MissionPhase.Briefing);
            if (changed) FocusLayer(layer);
        }

        void FocusLayer(MenuLayer layer)
        {
            if (EventSystem.current == null) return;
            Transform target = layer switch
            {
                MenuLayer.Home => _home != null ? _home.transform.Find("OpenCampaign") : null,
                MenuLayer.Pause => _pause != null ? _pause.transform.Find("Resume") : null,
                MenuLayer.Campaign => _campaignAction != null && _campaignAction.gameObject.activeInHierarchy
                    ? _campaignAction.transform
                    : (_primary != null ? _primary.transform : null),
                MenuLayer.Results => _resultsNext != null && _resultsNext.gameObject.activeInHierarchy
                    ? _resultsNext.transform
                    : (_resultsPrimary != null ? _resultsPrimary.transform : null),
                MenuLayer.Options => _options != null ? _options.transform.Find($"OptionsContent/Tabs/Tab{_optionsTab}") : null,
                _ => null
            };
            if (target != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        void OpenOptionsFromCurrent()
        {
            _optionsReturn = _layer == MenuLayer.None || _layer == MenuLayer.Options
                ? (mission != null && mission.Phase == MissionPhase.Paused ? MenuLayer.Pause : MenuLayer.Home)
                : _layer;
            if (_optionsReturn == MenuLayer.Results) _optionsReturn = MenuLayer.Campaign;
            _pendingDisplay = _previousDisplay = CurrentDisplay();
            _pendingExpert = _expert;
            _sensitivity.SetValueWithoutNotify(SavedSensitivity);
            _fov.SetValueWithoutNotify(SavedFov);
            _volume.SetValueWithoutNotify(SavedVolume);
            ShowLayer(MenuLayer.Options);
            SetOptionsTab(_optionsTab);
        }

        void CloseOptions()
        {
            var ret = _optionsReturn;
            if (mission != null && mission.Phase == MissionPhase.Paused && ret != MenuLayer.Pause)
                ret = MenuLayer.Pause;
            if (mission != null && mission.Phase == MissionPhase.Briefing &&
                (ret == MenuLayer.Pause || ret == MenuLayer.None))
                ret = MenuLayer.Home;
            ShowLayer(ret);
        }

        void SetOptionsTab(int tab)
        {
            _optionsTab = Mathf.Clamp(tab, 0, OptionTabNames.Length - 1);
            if (_optionPages != null)
            {
                for (int i = 0; i < _optionPages.Length; i++)
                    if (_optionPages[i] != null) _optionPages[i].SetActive(i == _optionsTab);
            }
            if (_tabLabels != null)
            {
                for (int i = 0; i < _tabLabels.Length; i++)
                {
                    bool on = i == _optionsTab;
                    if (_tabLabels[i] != null) _tabLabels[i].color = on ? Paper : Muted;
                    if (_tabUnderlines[i] != null) _tabUnderlines[i].enabled = on;
                }
            }
            RefreshOptionsChrome();
        }

        void RefreshOptionsChrome()
        {
            if (_optionsHelp == null) return;
            switch (_optionsTab)
            {
                case 0:
                    RefreshOptionsHelp("Jugabilidad",
                        "Elige dificultad y consulta el ritmo del contrato. Rol y equipo siguen en la campaña para no saturar esta pantalla.");
                    break;
                case 1:
                    RefreshOptionsHelp("Controles", "Sensibilidad del ratón y recordatorio de las acciones básicas del agente.");
                    break;
                case 2:
                    RefreshOptionsHelp("Gráficos", Application.isEditor
                        ? "En Unity, el modo de pantalla y la resolución se ajustan en la vista Game."
                        : "Selecciona el modo y la resolución. Aplicar o Aceptar inicia una prueba de pantalla de 15 segundos.");
                    break;
                default:
                    RefreshOptionsHelp("Audio", "Volumen maestro de la operación.");
                    break;
            }
            RefreshPendingOptions();
        }

        bool HasPendingDisplay => !Application.isEditor && _pendingDisplay != _previousDisplay;

        void RefreshPendingOptions()
        {
            string arrow = Application.isEditor ? "" : "   ›";
            _displayModeLabel.text = Application.isEditor ? "VISTA GAME" : DisplayModeLabel(_pendingDisplay.Mode) + arrow;
            _resolutionLabel.text = $"{_pendingDisplay.Size.x} × {_pendingDisplay.Size.y}" + arrow;
            _optionsDifficulty.text = (_pendingExpert ? "EXPERTO" : "ESTÁNDAR") + "   ›";
            _sensitivityText.text = "SENSIBILIDAD  " + _sensitivity.value.ToString("0.00");
            _fovText.text = "CAMPO DE VISIÓN  " + Mathf.RoundToInt(_fov.value) + "°";
            _volumeText.text = "VOLUMEN  " + Mathf.RoundToInt(_volume.value * 100f) + "%";
            _applyOptions.interactable = HasPendingDisplay || _pendingExpert != _expert
                || _sensitivity.value != SavedSensitivity || _fov.value != SavedFov || _volume.value != SavedVolume;
        }

        void RefreshOptionsHelp(string title, string body)
        {
            if (_optionsHelp == null) return;
            _optionsHelp.text = title.ToUpperInvariant() + "\n\n" + body;
        }

        void OpenContract(CampaignContract contract)
        {
            PlayerPrefs.Save();
            SceneManager.LoadScene(contract.Scene);
        }

        void OnCampaignAction()
        {
            if (mission == null) return;
            if (mission.Phase == MissionPhase.Briefing && _progress.IsUnlocked(CurrentContract))
            {
                PlayerPrefs.Save();
                _attempt = System.Guid.NewGuid();
                mission.StartMission(_role, _expert, _progress.Owns(_equipment) ? _equipment : CampaignEquipment.None);
                if (mission.Phase != MissionPhase.Playing) _attempt = System.Guid.Empty;
            }
            else if (mission.Phase == MissionPhase.Won && _attempt != System.Guid.Empty && !_rewardSaved)
            {
                SaveReward();
                _lastPhase = null;
                Refresh();
            }
            else if (mission.Phase == MissionPhase.Won && _rewardSaved)
                OpenContract(CurrentContract.Next ?? CampaignContract.Depot);
        }

        void CycleRole()
        {
            _role = _role == CampaignRole.Driver ? CampaignRole.Hacker : _role + 1;
            UpdatePreparation();
        }

        void ToggleDifficulty()
        {
            _expert = !_expert;
            UpdatePreparation();
        }

        void CycleEquipment()
        {
            _equipment = _equipment == CampaignEquipment.Beacon ? CampaignEquipment.None : _equipment + 1;
            UpdateEquipment();
        }

        void PurchaseEquipment()
        {
            if (_progress.TryPurchase(_equipment))
            {
                UpdateWallet();
                UpdateEquipment();
            }
            else _purchaseLabel.text = "COMPRA PENDIENTE · REINTENTAR";
        }

        void UpdateWallet() => _wallet.text = _progress.Available
            ? $"FONDOS   {_progress.Credits:N0} CR\nEXPERIENCIA   {_progress.Experience:N0} XP" : "PERFIL NO DISPONIBLE";

        void UpdateEquipment()
        {
            _equipmentLabel.text = CampaignEquipmentCatalog.Name(_equipment).ToUpperInvariant() + "   ›";
            bool briefing = mission.Phase == MissionPhase.Briefing && _progress.IsUnlocked(CurrentContract);
            bool owned = _progress.Owns(_equipment);
            _equipmentAction.gameObject.SetActive(briefing);
            _equipmentStatus.gameObject.SetActive(briefing && owned && _equipment != CampaignEquipment.None);
            _equipmentStatus.text = CampaignEquipmentCatalog.Benefit(_equipment);
            _purchaseAction.gameObject.SetActive(briefing && !owned);
            int cost = CampaignEquipmentCatalog.Price(_equipment);
            int xp = CampaignEquipmentCatalog.RequiredExperience(_equipment);
            _purchaseAction.interactable = _progress.Credits >= cost && _progress.Experience >= xp;
            _purchaseLabel.text = _purchaseAction.interactable ? $"COMPRAR POR {cost} CR" : $"REQUIERE {cost} CR Y {xp} XP";
        }

        void CycleResolution()
        {
            var choices = DisplaySizesFor(_pendingDisplay.Mode);
            int index = choices.IndexOf(_pendingDisplay.Size);
            _pendingDisplay.Size = choices[(index + 1) % choices.Count];
            RefreshPendingOptions();
            RefreshOptionsHelp("Resolución", "Pulsa para recorrer los tamaños disponibles. El cambio queda pendiente hasta Aplicar o Aceptar.");
        }

        void CycleDisplayMode()
        {
            _pendingDisplay.Mode = _pendingDisplay.Mode switch
            {
                FullScreenMode.Windowed => FullScreenMode.FullScreenWindow,
                FullScreenMode.FullScreenWindow => FullScreenMode.ExclusiveFullScreen,
                _ => FullScreenMode.Windowed
            };
            var choices = DisplaySizesFor(_pendingDisplay.Mode);
            if (!choices.Contains(_pendingDisplay.Size))
            {
                var requestedSize = _pendingDisplay.Size;
                var closest = choices[0];
                foreach (var size in choices)
                    if ((size - requestedSize).sqrMagnitude < (closest - requestedSize).sqrMagnitude) closest = size;
                _pendingDisplay.Size = closest;
            }
            RefreshPendingOptions();
            RefreshOptionsHelp("Modo de pantalla",
                "Ventana mantiene el escritorio visible. Sin bordes ocupa el monitor. Pantalla completa exclusiva usa el modo exclusivo del sistema.");
        }

        static string DisplayModeLabel(FullScreenMode mode) => mode switch
        {
            FullScreenMode.Windowed => "VENTANA",
            FullScreenMode.FullScreenWindow => "SIN BORDES",
            _ => "PANTALLA COMPLETA"
        };

        static (Vector2Int Size, FullScreenMode Mode) CurrentDisplay() =>
            (new Vector2Int(Screen.width, Screen.height), Screen.fullScreenMode);

        static List<Vector2Int> DisplaySizesFor(FullScreenMode mode)
        {
            var sizes = new List<Vector2Int>();
            if (mode == FullScreenMode.ExclusiveFullScreen)
            {
                foreach (var resolution in Screen.resolutions)
                {
                    var size = new Vector2Int(resolution.width, resolution.height);
                    if (size.y >= 720 && !sizes.Contains(size)) sizes.Add(size);
                }
            }
            else
            {
                var desktop = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
                foreach (var size in CommonDisplaySizes)
                    if (size.x <= desktop.x && size.y <= desktop.y) sizes.Add(size);
                if (desktop.x > 0 && desktop.y > 0 && !sizes.Contains(desktop)) sizes.Add(desktop);
            }
            if (sizes.Count == 0 || Screen.fullScreenMode == mode)
            {
                var currentSize = CurrentDisplay().Size;
                if (!sizes.Contains(currentSize)) sizes.Add(currentSize);
            }
            sizes.Sort((left, right) => left.x != right.x ? left.x.CompareTo(right.x) : left.y.CompareTo(right.y));
            return sizes;
        }

        static void RequestDisplay((Vector2Int Size, FullScreenMode Mode) display) =>
            Screen.SetResolution(display.Size.x, display.Size.y, display.Mode);

        static void SaveDisplay((Vector2Int Size, FullScreenMode Mode) display)
        {
            PlayerPrefs.SetInt(DisplayWidthKey, display.Size.x);
            PlayerPrefs.SetInt(DisplayHeightKey, display.Size.y);
            PlayerPrefs.SetInt(DisplayModeKey, (int)display.Mode);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RestoreConfirmedDisplay()
        {
            if (Application.isEditor || !PlayerPrefs.HasKey(DisplayModeKey)) return;
            var saved = (Size: new Vector2Int(PlayerPrefs.GetInt(DisplayWidthKey), PlayerPrefs.GetInt(DisplayHeightKey)),
                Mode: (FullScreenMode)PlayerPrefs.GetInt(DisplayModeKey));
            if (saved == CurrentDisplay()) return;
            if (saved.Mode == FullScreenMode.ExclusiveFullScreen && !DisplaySizesFor(saved.Mode).Contains(saved.Size)) return;
            if (saved.Size.x <= 0 || saved.Size.y <= 0
                || saved.Size.x > Display.main.systemWidth || saved.Size.y > Display.main.systemHeight) return;
            RequestDisplay(saved);
        }

        void SubmitOptions(bool close)
        {
            if (_displayConfirmation.activeSelf) return;
            if (HasPendingDisplay)
            {
                _previousDisplay = CurrentDisplay();
                if (_pendingDisplay != _previousDisplay)
                {
                    SaveDisplay(_previousDisplay);
                    _closeAfterConfirmation = close;
                    _displayConfirmationUntil = Time.realtimeSinceStartup + DisplayConfirmationSeconds;
                    _optionsContent.interactable = _optionsContent.blocksRaycasts = false;
                    _displayConfirmation.SetActive(true);
                    EventSystem.current?.SetSelectedGameObject(_revertDisplay.gameObject);
                    UpdateDisplayConfirmation();
                    RequestDisplay(_pendingDisplay);
                    return;
                }
            }
            CommitOptions(close);
        }

        void UpdateDisplayConfirmation()
        {
            if (!_displayConfirmation.activeSelf) return;
            float remaining = _displayConfirmationUntil - Time.realtimeSinceStartup;
            if (remaining <= 0f)
                RevertDisplay();
            else
                _displayCountdown.text = $"Se restaurarán los ajustes anteriores en {Mathf.CeilToInt(remaining)} s.";
        }

        void KeepDisplay()
        {
            _pendingDisplay = _previousDisplay = CurrentDisplay();
            SaveDisplay(_previousDisplay);
            DismissDisplayConfirmation();
            CommitOptions(_closeAfterConfirmation);
        }

        void RevertDisplay()
        {
            RequestDisplay(_previousDisplay);
            _pendingDisplay = _previousDisplay;
            DismissDisplayConfirmation();
            RefreshPendingOptions();
        }

        void DismissDisplayConfirmation()
        {
            _displayConfirmation.SetActive(false);
            _optionsContent.interactable = _optionsContent.blocksRaycasts = true;
            FocusLayer(MenuLayer.Options);
        }

        void UpdatePreparation()
        {
            if (_roleLabel != null)
                _roleLabel.text = "ROL   " + CampaignRoles.Name(_role).ToUpperInvariant() + "    ›";
            if (_difficultyLabel != null && _difficultyLabel.name != "OptionsDifficultyValue")
                _difficultyLabel.text = _expert ? "EXPERTO    ›" : "ESTÁNDAR    ›";
            if (_missionNote != null)
            {
                _missionNote.text = CampaignRoles.Perk(_role)
                    + (_expert ? "\nExperto: detección +25 % · reloj −20 % · premio +25 %" : "");
            }
            if (_phaseTag != null && mission != null && mission.Phase == MissionPhase.Briefing)
                _phaseTag.text = BriefingTag(_expert);
        }

        string BriefingTag(bool expert)
        {
            int seconds = Mathf.CeilToInt(mission.StartingSeconds(expert));
            return $"CONTRATO {CurrentContract.Number:00}  /  {seconds / 60:00}:{seconds % 60:00}";
        }

        void SaveReward()
        {
            if (_attempt != System.Guid.Empty && !_rewardSaved)
                _rewardSaved = _progress.TryReward(CurrentContract, _attempt, mission.PeakAlarmLevel, mission.RemainingSeconds, out _reward, _expert, mission.IntelRecovered);
        }

        void OnPrimary()
        {
            if (mission == null) return;
            PlayerPrefs.Save();
            if (mission.Phase == MissionPhase.Briefing)
            {
                _attempt = System.Guid.Empty;
                mission.StartMission();
            }
            else if (mission.Phase == MissionPhase.Paused) mission.TogglePause();
            else if (mission.Phase == MissionPhase.Won || mission.Phase == MissionPhase.Lost) mission.RestartMission();
        }

        static void Quit()
        {
            PlayerPrefs.Save();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void Refresh()
        {
            if (_canvas == null || mission == null) return;
            var displaySize = new Vector2Int(Screen.width, Screen.height);
            if (Application.isEditor && _displaySize != displaySize)
            {
                _displaySize = displaySize;
                _pendingDisplay.Size = displaySize;
                RefreshPendingOptions();
            }
            bool holdingTitle = _titleHoldActive;
            bool playing = mission.Phase == MissionPhase.Playing;
            bool lost = mission.Phase == MissionPhase.Lost;
            bool paused = mission.Phase == MissionPhase.Paused;
            bool briefing = mission.Phase == MissionPhase.Briefing;
            bool won = mission.Phase == MissionPhase.Won;

            _hud.SetActive(playing && !holdingTitle);
            _healthHud?.SetVisible(playing && !holdingTitle);
            _menu.SetActive(!playing);
            if (_gameOver != null) _gameOver.SetActive(lost);

            if (!playing)
            {
                if (lost) ShowLayer(MenuLayer.None);
                else if (paused && _layer != MenuLayer.Options) ShowLayer(MenuLayer.Pause);
                else if (won && _layer != MenuLayer.Options) ShowLayer(MenuLayer.Results);
                else if (briefing && _layer != MenuLayer.Options && _layer != MenuLayer.Campaign
                         && _layer != MenuLayer.Home)
                    ShowLayer(MenuLayer.Home);
                else if (briefing && (_layer == MenuLayer.Pause || _layer == MenuLayer.Results))
                    ShowLayer(MenuLayer.Home);
            }
            else
            {
                _layer = MenuLayer.None;
                if (mission != null) mission.UiBlocksPause = false;
            }

            if (mission.CurrentInstruction != null)
                _objective.text = mission.CurrentInstruction;
            else if (mission.Objectives != null && mission.Objectives.RequiredCount > 0)
                _objective.text = "OBJETIVOS  " + mission.Objectives.CompletedRequiredCount + " / " + mission.Objectives.RequiredCount
                    + "   ·   BOTÍN " + mission.DepositedCount + " / " + mission.RequiredLoot;
            else
                _objective.text = mission.DepositedCount >= mission.RequiredLoot
                    ? "BOTÍN ASEGURADO. VUELVE AL PUNTO DE EXTRACCIÓN."
                    : "DEPOSITA EL BOTÍN  " + mission.DepositedCount + " / " + mission.RequiredLoot;
            var item = mission.Carrier != null ? mission.Carrier.CarriedItem : null;
            _cargo.text = (item != null ? "CARGA " + item.DisplayName.ToUpperInvariant() + " · G" : "MANOS LIBRES")
                + " · Q DEFENSA " + mission.DefenseUses + "/" + mission.DefenseCapacity
                + (mission.DefenseCooldown > 0f ? " · " + Mathf.CeilToInt(mission.DefenseCooldown) + "s" : "")
                + " · REFUERZOS " + mission.ReinforcementCount;
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, mission.RemainingSeconds));
            _clock.text = MissionHudStyle.Clock(seconds);
            bool emergency = playing && mission.AlarmLevel == 3;
            bool alarmMax = playing && mission.Alarm >= .999f;
            bool underMinute = playing && seconds <= 60;
            bool underTen = playing && seconds <= 10;
            _clock.color = underTen || emergency ? MissionHudStyle.Danger
                : underMinute ? new Color(.92f, .72f, .42f) : MissionHudStyle.Paper;
            _clock.fontSize = underTen ? 44 : 36;
            _alarmText.text = "ALARMA  " + Mathf.RoundToInt(mission.Alarm * 100f) + "%";
            _alarmText.color = emergency || alarmMax ? MissionHudStyle.Danger : MissionHudStyle.Muted;
            if (_alarmRule != null) _alarmRule.color = emergency || alarmMax ? MissionHudStyle.Danger : MissionHudStyle.Line;
            _emergency.enabled = emergency;
            if (emergency)
                _emergency.text = "EVACUACIÓN  ·  " + MissionHudStyle.Clock(Mathf.CeilToInt(mission.EmergencyRemaining));

            if (_urgencyVignette != null)
            {
                if (underTen) _urgencyVignette.color = new Color(.75f, .1f, .1f, .42f + .08f * Mathf.Sin(Time.unscaledTime * 8f));
                else if (emergency || alarmMax) _urgencyVignette.color = new Color(.7f, .12f, .12f, .28f);
                else if (underMinute) _urgencyVignette.color = new Color(.55f, .28f, .08f, .18f);
                else _urgencyVignette.color = Color.clear;
            }

            string banner = "";
            Color bannerColor = new Color(.14f, .08f, .04f, .82f);
            if (underTen) { banner = "ÚLTIMOS SEGUNDOS"; bannerColor = new Color(.22f, .05f, .05f, .88f); }
            else if (emergency || alarmMax) { banner = "ALARMA AL MÁXIMO  ·  EVACÚA"; bannerColor = new Color(.2f, .05f, .05f, .86f); }
            else if (underMinute) { banner = "QUEDA MENOS DE UN MINUTO"; bannerColor = new Color(.16f, .09f, .04f, .84f); }
            if (_bannerPlate != null)
            {
                bool showBanner = playing && !holdingTitle && banner.Length > 0;
                _bannerPlate.gameObject.SetActive(showBanner);
                if (showBanner)
                {
                    _bannerPlate.color = bannerColor;
                    _bannerLabel.text = banner;
                    _bannerLabel.color = underTen || emergency || alarmMax ? MissionHudStyle.Danger : MissionHudStyle.Paper;
                }
            }

            bool down = playing && mission.Health != null && mission.Health.IsIncapacitated;
            bool recovering = down && mission.SelfRecoveryAvailable && mission.Health.IsAlive && mission.RecoveryProgress > 0f;
            string tip = mission.StatusMessage;
            if (down)
                tip = mission.SelfRecoveryAvailable && mission.Health.IsAlive
                    ? "MANTÉN F PARA RECUPERARTE"
                    : "AGENTE FUERA DE COMBATE";
            else if (emergency && string.IsNullOrEmpty(tip))
                tip = "Reúne al equipo en la extracción antes de que se cierre la ruta.";
            _status.text = tip ?? "";
            bool showTip = playing && !holdingTitle && !string.IsNullOrEmpty(_status.text);

            string context = mission.DepositedCount >= mission.RequiredLoot
                ? "E EN EL TERMINAL PARA EVACUAR"
                : item != null
                    ? "E EN EL TERMINAL PARA ENTREGAR  ·  MANTÉN E PARA SOLTAR"
                    : playing && CurrentContract == CampaignContract.Depot && mission.DepositedCount == 0
                        ? DepotTutorialHint()
                        : "";
            _contextHint.text = context;
            bool showContext = playing && !holdingTitle && context.Length > 0;
            if (_contextPlate != null)
            {
                _contextPlate.gameObject.SetActive(showContext);
                if (showContext)
                {
                    float width = Mathf.Clamp(36f + _contextHint.preferredWidth, 280f, 900f);
                    _contextPlate.rectTransform.sizeDelta = new Vector2(width, 36f);
                    _contextHint.rectTransform.sizeDelta = new Vector2(width - 24f, 32f);
                    _contextPlate.rectTransform.anchoredPosition = new Vector2(0, showTip ? 188f : 156f);
                }
            }

            if (_tipPlate != null)
            {
                _tipPlate.gameObject.SetActive(showTip);
                if (showTip)
                {
                    float width = Mathf.Clamp(48f + _status.preferredWidth, 320f, 980f);
                    float height = recovering || (down && mission.SelfRecoveryAvailable && mission.Health.IsAlive) ? 64f : 44f;
                    _tipPlate.rectTransform.sizeDelta = new Vector2(width, height);
                    _status.rectTransform.sizeDelta = new Vector2(width - 30f, 28f);
                    _tipPlate.color = down || emergency ? new Color(.14f, .04f, .04f, .84f) : MissionHudStyle.PanelSoft;
                    _tipPlate.rectTransform.anchoredPosition = new Vector2(0, 110f);
                }
            }

            bool showHold = playing && !holdingTitle && down && mission.SelfRecoveryAvailable && mission.Health.IsAlive;
            if (_holdTrack != null)
            {
                _holdTrack.gameObject.SetActive(showHold);
                _holdLabel.gameObject.SetActive(showHold);
                if (showHold)
                {
                    float progress = Mathf.Clamp01(mission.RecoveryProgress / 3f);
                    _holdFill.rectTransform.sizeDelta = new Vector2(220f * progress, 5f);
                    _holdFill.color = MissionHudStyle.Paper;
                    _holdLabel.text = progress > 0f ? "RECUPERANDO" : "MANTÉN F";
                }
            }

            bool spotted = playing && !holdingTitle && mission.Detected &&
                (mission.Health == null || !mission.Health.IsIncapacitated);
            if (_detectionPlate != null)
            {
                _detectionPlate.gameObject.SetActive(spotted);
                if (spotted)
                    _detectionPlate.color = new Color(.2f, .04f, .04f, .82f + .08f * Mathf.Sin(Time.unscaledTime * 7f));
            }
            _detection.enabled = spotted;

            if (won) FillResults(seconds);

            if (_lastPhase == mission.Phase) return;
            var previous = _lastPhase;
            _lastPhase = mission.Phase;
            if (mission.Phase == MissionPhase.Playing && previous == MissionPhase.Briefing)
                BeginTitleCard(CurrentContract);
            if (mission.Phase == MissionPhase.Won) SaveReward();
            if (mission.Phase == MissionPhase.Briefing) ShowLayer(MenuLayer.Home);
            if (mission.Phase == MissionPhase.Paused) ShowLayer(MenuLayer.Pause);
            if (mission.Phase == MissionPhase.Won)
            {
                FillResults(seconds);
                ShowLayer(MenuLayer.Results);
            }

            CampaignContract contract = CurrentContract;
            if (_routeCard != null) _routeCard.gameObject.SetActive(mission.Phase == MissionPhase.Briefing);
            if (_body != null) _body.rectTransform.sizeDelta = new Vector2(mission.Phase == MissionPhase.Briefing ? 540 : 925, 140);
            if (_routeName != null)
                _routeName.text = CampaignAnnex.RouteName(contract) +
                    (CampaignAnnex.RouteIsEast(contract) ? " · ala este" : " · ala oeste");
            _contract.text = contract.Title.ToUpperInvariant();
            foreach (var entry in CampaignContract.All)
            {
                var button = _contractButtons[entry.Number - 1];
                var label = button.GetComponentInChildren<Text>();
                string mark = entry == contract ? "›" : _progress.IsCleared(entry) ? "·" : " ";
                label.text = $"{mark}  {MissionHudStyle.Roman(entry.Number)}   {entry.Title.ToUpperInvariant()}";
                label.color = entry == contract ? Paper : _progress.IsUnlocked(entry) ? MissionHudStyle.PaperDim : Muted;
                var frame = button.GetComponent<Image>();
                if (frame != null)
                    frame.color = entry == contract ? new Color(1f, 1f, 1f, .08f) : Color.clear;
                button.interactable = entry != contract && Application.CanStreamedLevelBeLoaded(entry.Scene);
            }
            UpdateWallet();
            UpdateEquipment();
            _restart.gameObject.SetActive(false);
            _coop.gameObject.SetActive(mission.Phase == MissionPhase.Briefing &&
                Application.CanStreamedLevelBeLoaded(contract.CoopScene));
            _campaignAction.gameObject.SetActive(false);
            _roleAction.gameObject.SetActive(false);
            _difficultyAction.gameObject.SetActive(false);
            _missionNote.text = "";
            switch (mission.Phase)
            {
                case MissionPhase.Briefing:
                    _phaseTag.text = BriefingTag(false);
                    _title.text = contract.Title;
                    _body.text = contract.Briefing;
                    _missionNote.text = _progress.IsUnlocked(contract)
                        ? "Controles en partida · Esc pausa"
                        : (_progress.Available ? $"Completa {contract.Previous?.Title} para abrir este golpe."
                            : "Perfil no disponible. Práctica y cooperativo siguen abiertos.");
                    bool unlocked = _progress.IsUnlocked(contract);
                    _roleAction.gameObject.SetActive(unlocked);
                    _difficultyAction.gameObject.SetActive(unlocked);
                    if (unlocked) UpdatePreparation();
                    _campaignAction.gameObject.SetActive(unlocked);
                    _campaignLabel.text = "JUGAR EN CAMPAÑA";
                    _primaryLabel.text = "PRÁCTICA";
                    break;
                case MissionPhase.Paused:
                    break;
                case MissionPhase.Won:
                    FillResults(seconds);
                    break;
                case MissionPhase.Lost:
                    if (_gameOverReason != null)
                        _gameOverReason.text = $"{mission.StatusMessage}\nBotín asegurado: {mission.DepositedCount} / {mission.RequiredLoot}";
                    break;
            }
            if (EventSystem.current != null)
            {
                if (playing) EventSystem.current.SetSelectedGameObject(null);
                else if (lost && _gameOverRestart != null)
                    EventSystem.current.SetSelectedGameObject(_gameOverRestart.gameObject);
                else if (_layer == MenuLayer.Results || _layer == MenuLayer.Options)
                {
                    // FocusLayer already selected on layer change.
                }
                else if (_layer == MenuLayer.Pause || _layer == MenuLayer.Home)
                    FocusLayer(_layer);
                else if (_layer == MenuLayer.Campaign)
                    EventSystem.current.SetSelectedGameObject((_campaignAction.gameObject.activeSelf ? _campaignAction : _primary).gameObject);
            }
        }

        void FillResults(int seconds)
        {
            if (_results == null || mission == null) return;
            CampaignContract contract = CurrentContract;
            bool campaignComplete = contract.Next == null && _attempt != System.Guid.Empty && _rewardSaved;
            bool practice = _attempt == System.Guid.Empty;
            _resultsTag.text = campaignComplete ? "CAMPAÑA COMPLETADA" : practice ? "PRÁCTICA COMPLETADA" : "CONTRATO COMPLETADO";
            _resultsTitle.text = "EXTRACCIÓN CONFIRMADA";
            string body = $"Botín  {mission.DepositedCount} / {mission.RequiredLoot}    ·    Tiempo  {seconds / 60:00}:{seconds % 60:00}";
            if (!string.IsNullOrEmpty(mission.StatusMessage)) body = mission.StatusMessage + "\n" + body;
            if (mission.IntelRecovered) body += "\nRegistro de servicio recuperado.";
            _resultsBody.text = body;
            if (practice) _resultsReward.text = "Sin recompensa de campaña.";
            else if (_rewardSaved) _resultsReward.text = $"+{_reward.Credits} CR    /    +{_reward.Experience} XP";
            else _resultsReward.text = "Premio pendiente de guardado.";
            if (campaignComplete)
                _resultsLink.text = "Los cinco contratos quedan cerrados. El equipo puede volver al inicio.";
            else if (practice)
                _resultsLink.text = "La práctica no desbloquea el siguiente golpe.";
            else if (contract.Next != null)
                _resultsLink.text = "Siguiente golpe: " + contract.Next.Title + ".";
            else
                _resultsLink.text = "";
            if (_resultsNext != null)
            {
                _resultsNext.gameObject.SetActive(!practice);
                var label = _resultsNext.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = !_rewardSaved ? "REINTENTAR GUARDADO" :
                        campaignComplete ? "VOLVER AL INICIO" : "SIGUIENTE CONTRATO";
            }
            if (_resultsPrimary != null)
            {
                var label = _resultsPrimary.GetComponentInChildren<Text>();
                if (label != null) label.text = "VOLVER AL BRIEFING";
            }
        }

        string DepotTutorialHint()
        {
            if (mission.Player == null) return "";
            if (!_tutorialMoved)
            {
                _tutorialMoved = Vector3.Distance(_tutorialOrigin, mission.Player.transform.position) > 1.5f;
                if (!_tutorialMoved) return "WASD PARA MOVERTE  ·  RATÓN PARA MIRAR";
            }
            _tutorialCrouched |= mission.Player.IsCrouching;
            return _tutorialCrouched
                ? "MIRA UN EXPEDIENTE Y MANTÉN E PARA RECOGERLO"
                : "CTRL PARA AGACHARTE Y PASAR JUNTO A LA SEGURIDAD";
        }

        void BeginTitleCard(CampaignContract contract)
        {
            if (_titleCard == null || contract == null) return;
            _titleCardChapter.text = "CAPÍTULO  " + MissionHudStyle.Roman(contract.Number);
            _titleCardName.text = contract.Title.ToUpperInvariant();
            _titleCard.SetActive(true);
            _titleHoldActive = true;
            _titleCardUntil = Time.unscaledTime + 2.75f;
            _savedTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
            Time.timeScale = 0f;
            mission?.SetPresentationHold(true);
        }

        void EndTitleCard()
        {
            if (!_titleHoldActive) return;
            _titleHoldActive = false;
            if (_titleCard != null) _titleCard.SetActive(false);
            Time.timeScale = _savedTimeScale <= 0f ? 1f : _savedTimeScale;
            mission?.SetPresentationHold(false);
        }

        static float SavedSensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, .12f), .03f, .5f);
        static float SavedFov => Mathf.Clamp(PlayerPrefs.GetFloat(FovKey, 75f), 60f, 100f);
        static float SavedVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));

        void CommitOptions(bool close)
        {
            PlayerPrefs.SetFloat(SensitivityKey, _sensitivity.value);
            PlayerPrefs.SetFloat(FovKey, _fov.value);
            PlayerPrefs.SetFloat(VolumeKey, _volume.value);
            PlayerPrefs.Save();
            _expert = _pendingExpert;
            UpdatePreparation();
            ApplySettings();
            RefreshPendingOptions();
            if (close) CloseOptions();
            else if (EventSystem.current?.currentSelectedGameObject == _applyOptions.gameObject) FocusLayer(MenuLayer.Options);
        }

        void ApplySettings()
        {
            if (_sensitivity == null) return;
            if (mission != null && mission.Player != null)
            {
                mission.Player.MouseSensitivity = SavedSensitivity;
                mission.Player.FieldOfView = SavedFov;
            }
            AudioListener.volume = SavedVolume;
        }

        void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            _eventSystem = new GameObject("MissionEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = _eventSystem.GetComponent<InputSystemUIInputModule>();
            _uiActions = ScriptableObject.CreateInstance<InputActionAsset>();
            _uiActions.name = "OperationHeistLocalUI";
            var map = _uiActions.AddActionMap("UI");
            var point = map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            var click = map.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            var scroll = map.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            var move = map.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            var submit = map.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            submit.AddBinding("<Keyboard>/space");
            module.actionsAsset = _uiActions;
            module.point = InputActionReference.Create(point);
            module.leftClick = InputActionReference.Create(click);
            module.scrollWheel = InputActionReference.Create(scroll);
            module.move = InputActionReference.Create(move);
            module.submit = InputActionReference.Create(submit);
            module.cancel = null;
            _uiActions.Enable();
        }

        void SectionHeader(Transform parent, string text, Vector2 position)
        {
            Label(parent, "Section_" + text, text, position, new Vector2(400, 28), 18, Muted);
        }

        Button OptionRow(Transform parent, string name, Vector2 position, string caption,
            UnityEngine.Events.UnityAction action, out Text valueLabel)
        {
            Label(parent, name + "Caption", caption, position, new Vector2(360, 36), 20, Paper);
            var button = ActionButton(parent, name, "—   ›", new Vector2(position.x + 380f, position.y),
                new Vector2(420, 40), Color.clear, action);
            valueLabel = button.GetComponentInChildren<Text>();
            valueLabel.name = "Value";
            valueLabel.fontSize = 20;
            valueLabel.alignment = TextAnchor.MiddleRight;
            return button;
        }

        Button TypoButton(Transform parent, string name, string caption, Vector2 position, Vector2 size,
            int fontSize, UnityEngine.Events.UnityAction action, TextAnchor alignment)
        {
            var rect = Box(name, parent, position, size, Color.clear, new Vector2(alignment == TextAnchor.MiddleCenter ? .5f : 0f, 1f));
            if (alignment == TextAnchor.MiddleCenter)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
                rect.anchoredPosition = position;
            }
            var button = rect.gameObject.AddComponent<Button>();
            var graphic = rect.GetComponent<Image>();
            graphic.raycastTarget = true;
            graphic.color = new Color(1f, 1f, 1f, .02f);
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.15f);
            colors.selectedColor = new Color(1.35f, 1.35f, 1.28f);
            colors.pressedColor = new Color(.8f, .8f, .78f);
            button.colors = colors;
            var label = Label(rect, "Label", caption, Vector2.zero, size, fontSize, Paper);
            label.alignment = alignment;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            button.onClick.AddListener(() =>
            {
                if (_menuAudio == null) _menuAudio = ContractSfx.CreateSource(gameObject, false);
                _menuAudio.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Latch), .26f);
                action();
            });
            _navigation.Add(button);
            return button;
        }

        Button SoftTypoButton(Transform parent, string name, string caption, Vector2 position, Vector2 size,
            int fontSize, UnityEngine.Events.UnityAction action)
        {
            var button = TypoButton(parent, name, caption, position, size, fontSize, action, TextAnchor.MiddleCenter);
            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = new Color(Paper.r, Paper.g, Paper.b, .92f);
                SoftGlow(label);
            }
            return button;
        }

        Button SoftActionButton(Transform parent, string name, string caption, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, TextAnchor alignment, int fontSize)
        {
            var rect = Box(name, parent, position, size, new Color(1f, 1f, 1f, .03f), new Vector2(0, 1));
            var button = rect.gameObject.AddComponent<Button>();
            var graphic = rect.GetComponent<Image>();
            graphic.raycastTarget = true;
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.12f);
            colors.selectedColor = new Color(1.28f, 1.28f, 1.2f);
            colors.pressedColor = new Color(.78f, .78f, .76f);
            button.colors = colors;
            var label = Label(rect, "Label", caption, Vector2.zero, size, fontSize, Paper);
            label.alignment = alignment;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = alignment == TextAnchor.MiddleLeft ? new Vector2(8f, 0f) : Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            SoftGlow(label);
            button.onClick.AddListener(() =>
            {
                if (_menuAudio == null) _menuAudio = ContractSfx.CreateSource(gameObject, false);
                _menuAudio.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Latch), .26f);
                action();
            });
            _navigation.Add(button);
            return button;
        }

        static void SoftGlow(Text label)
        {
            if (label == null) return;
            var outline = label.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, .72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, Color color, Vector2 anchor)
        {
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = MissionHudStyle.WhiteSprite();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        Text Label(Transform parent, string name, string content, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font; text.fontSize = fontSize; text.text = content; text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, .5f);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        Button ActionButton(Transform parent, string name, string caption, Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
        {
            Color plate = color.a <= .01f ? new Color(1f, 1f, 1f, .04f) : color;
            var rect = Box(name, parent, position, size, plate, new Vector2(0, 1));
            var button = rect.gameObject.AddComponent<Button>();
            var graphic = rect.GetComponent<Image>();
            graphic.raycastTarget = true;
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.12f);
            colors.selectedColor = new Color(1.25f, 1.25f, 1.2f);
            colors.pressedColor = new Color(.75f, .75f, .74f);
            button.colors = colors;
            var label = Label(rect, "Label", caption, Vector2.zero, size, 22, Paper);
            label.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(() =>
            {
                if (_menuAudio == null) _menuAudio = ContractSfx.CreateSource(gameObject, false);
                _menuAudio.PlayOneShot(ContractSfx.Get(ContractSfx.Cue.Latch), .26f);
                action();
            });
            _navigation.Add(button);
            return button;
        }

        Slider Setting(Transform parent, string name, Vector2 position, string caption, float min, float max, float value, out Text label)
        {
            label = Label(parent, name + "Label", caption, position, new Vector2(420, 28), 18, Paper);
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position + new Vector2(0, -40); rect.sizeDelta = new Vector2(420, 28);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            var track = Box("Track", rect, new Vector2(0, -12), new Vector2(420, 2), MissionHudStyle.Line, new Vector2(0, 1));
            track.GetComponent<Image>().raycastTarget = false;
            var handleArea = Rect("HandleArea", rect); Stretch(handleArea);
            handleArea.offsetMin = new Vector2(8, 0); handleArea.offsetMax = new Vector2(-8, 0);
            var handle = Box("Handle", handleArea, Vector2.zero, new Vector2(14, 22), Paper, new Vector2(.5f, .5f));
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = min; slider.maxValue = max;
            slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max));
            var colors = slider.colors; colors.selectedColor = Sage; colors.highlightedColor = Sage; slider.colors = colors;
            _navigation.Add(slider);
            return slider;
        }
    }
}
