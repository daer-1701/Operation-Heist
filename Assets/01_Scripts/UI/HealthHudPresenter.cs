using OperationHeist.Player;
using UnityEngine;
using UnityEngine.UI;

namespace OperationHeist.UI
{
    [DisallowMultipleComponent, DefaultExecutionOrder(260)]
    public sealed class HealthHudPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        private Canvas _canvas;
        private Image _fill;
        private Image _panel;
        private Image _damageVignette;
        private Text _label;
        private Font _font;
        private bool _visible = true;
        private float _lastHealth = -1f;
        private float _damageFlash;

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            Refresh();
        }

        public void Configure(PlayerHealth value)
        {
            Unsubscribe();
            health = value;
            _lastHealth = -1f;
            if (isActiveAndEnabled) Subscribe();
            Refresh();
        }

        private void Awake()
        {
            _font = MissionHudStyle.ResolveFont();
            if (health == null) health = GetComponent<PlayerHealth>();
            Build();
        }

        private void Start()
        {
            if (health == null) health = GetComponent<PlayerHealth>() ?? FindFirstObjectByType<PlayerHealth>();
            Subscribe();
            Refresh();
        }

        private void OnEnable() { Subscribe(); if (_canvas != null) _canvas.enabled = _visible; }
        private void OnDisable()
        {
            Unsubscribe();
            if (_canvas != null) _canvas.enabled = false;
        }
        private void OnDestroy()
        {
            Unsubscribe();
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void Subscribe()
        {
            if (health == null) return;
            health.Changed -= Refresh;
            health.Changed += Refresh;
        }

        private void Unsubscribe()
        {
            if (health != null) health.Changed -= Refresh;
        }

        private void Build()
        {
            var root = new GameObject("HealthHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 22;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            // Edge vignette flash used by many FPS/horror titles when health drops.
            _damageVignette = MissionHudStyle.Plate(root.transform, "DamageVignette", MissionHudStyle.Center,
                Vector2.zero, new Vector2(1920, 1080), Color.clear);
            var vigRect = _damageVignette.rectTransform;
            vigRect.anchorMin = Vector2.zero;
            vigRect.anchorMax = Vector2.one;
            vigRect.offsetMin = vigRect.offsetMax = Vector2.zero;
            _damageVignette.sprite = MissionHudStyle.VignetteSprite();
            _damageVignette.raycastTarget = false;

            _panel = MissionHudStyle.SoftPlate(root.transform, "HealthPanel", MissionHudStyle.BottomLeft,
                new Vector2(40, 36), new Vector2(248, 42), MissionHudStyle.Panel);
            _label = MissionHudStyle.Label(_panel.transform, "Label", _font, MissionHudStyle.TopLeft,
                new Vector2(14, -8), new Vector2(220, 26), 20, MissionHudStyle.Paper, TextAnchor.MiddleLeft);
            var track = MissionHudStyle.Plate(_panel.transform, "Track", MissionHudStyle.TopLeft,
                new Vector2(14, -32), new Vector2(196, 3), new Color(.52f, .57f, .56f, .35f));
            _fill = MissionHudStyle.Plate(track.transform, "Fill", MissionHudStyle.TopLeft,
                Vector2.zero, new Vector2(196, 3), MissionHudStyle.Paper);
        }

        private void LateUpdate()
        {
            if (_damageVignette == null) return;
            if (_damageFlash > 0f)
            {
                _damageFlash = Mathf.Max(0f, _damageFlash - Time.unscaledDeltaTime);
                float t = Mathf.Clamp01(_damageFlash / .55f);
                _damageVignette.color = new Color(.78f, .12f, .14f, .55f * t);
            }
            else if (_damageVignette.color.a > 0f)
                _damageVignette.color = Color.clear;
        }

        private void Refresh()
        {
            if (_fill == null || health == null) return;
            bool show = isActiveAndEnabled && _visible && health.isActiveAndEnabled;
            _canvas.enabled = show;
            if (!show) return;

            if (_lastHealth >= 0f && health.CurrentHealth < _lastHealth - .05f && !health.IsIncapacitated)
                _damageFlash = .55f;
            _lastHealth = health.CurrentHealth;

            float bleedNorm = health.BleedoutDuration > 0f ? health.BleedoutRemaining / health.BleedoutDuration : 0f;
            float width = 196f * (health.IsIncapacitated ? Mathf.Clamp01(bleedNorm) : health.NormalizedHealth);
            _fill.rectTransform.sizeDelta = new Vector2(width, 3f);
            _fill.color = health.IsIncapacitated
                ? MissionHudStyle.Danger
                : Color.Lerp(MissionHudStyle.Danger, MissionHudStyle.Paper, health.NormalizedHealth);
            _label.color = health.IsIncapacitated ? MissionHudStyle.Danger : MissionHudStyle.Paper;
            _panel.color = health.IsIncapacitated
                ? new Color(.18f, .05f, .05f, .82f)
                : MissionHudStyle.Panel;
            _label.text = health.IsIncapacitated
                ? (health.IsAlive ? "DERRIBADO" : "FUERA DE COMBATE")
                : "VITALIDAD  " + Mathf.CeilToInt(health.CurrentHealth);
        }
    }
}
