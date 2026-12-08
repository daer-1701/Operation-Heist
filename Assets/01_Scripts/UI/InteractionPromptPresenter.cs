using OperationHeist.Player;
using UnityEngine;
using UnityEngine.UI;

namespace OperationHeist.UI
{
    [RequireComponent(typeof(PlayerInteractor)), DefaultExecutionOrder(200)]
    public sealed class InteractionPromptPresenter : MonoBehaviour
    {
        private PlayerInteractor _interactor;
        private Canvas _canvas;
        private Text _prompt;
        private Text _feedback;
        private Image _reticle;
        private Image _disc;
        private Image _icon;
        private Image _holdRing;
        private Image _promptPlate;
        private Image _tipPlate;
        private float _feedbackUntil;

        private void Awake()
        {
            _interactor = GetComponent<PlayerInteractor>();
            var root = new GameObject("InteractionHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 21;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var font = MissionHudStyle.ResolveFont();

            _reticle = MissionHudStyle.Plate(root.transform, "Reticle", MissionHudStyle.Center,
                Vector2.zero, new Vector2(4, 4), MissionHudStyle.Paper);

            _disc = MissionHudStyle.Plate(root.transform, "PromptDisc", MissionHudStyle.Center,
                new Vector2(0, 10), new Vector2(58, 58), new Color(1f, 1f, 1f, .95f));
            _disc.sprite = MissionHudStyle.DiscSprite();
            _disc.preserveAspect = true;
            _disc.enabled = false;

            _holdRing = MissionHudStyle.Plate(_disc.transform, "HoldRing", MissionHudStyle.Center,
                Vector2.zero, new Vector2(64, 64), MissionHudStyle.Paper);
            _holdRing.sprite = MissionHudStyle.RingSprite();
            _holdRing.type = Image.Type.Filled;
            _holdRing.fillMethod = Image.FillMethod.Radial360;
            _holdRing.fillOrigin = (int)Image.Origin360.Top;
            _holdRing.fillClockwise = true;
            _holdRing.fillAmount = 0f;
            _holdRing.preserveAspect = true;
            _holdRing.enabled = false;

            _icon = MissionHudStyle.Plate(_disc.transform, "ActionIcon", MissionHudStyle.Center,
                Vector2.zero, new Vector2(28, 28), MissionHudStyle.Paper);
            _icon.sprite = MissionHudStyle.IconUse();
            _icon.preserveAspect = true;
            _icon.enabled = false;

            _promptPlate = MissionHudStyle.SoftPlate(root.transform, "PromptPlate", MissionHudStyle.Center,
                new Vector2(0, -36), new Vector2(280, 34), MissionHudStyle.PanelSoft);
            _prompt = MissionHudStyle.Label(_promptPlate.transform, "Prompt", font, MissionHudStyle.Center,
                Vector2.zero, new Vector2(260, 30), 17, MissionHudStyle.Paper, TextAnchor.MiddleCenter);
            _promptPlate.gameObject.SetActive(false);

            _tipPlate = MissionHudStyle.SoftPlate(root.transform, "FeedbackPlate", MissionHudStyle.BottomCenter,
                new Vector2(0, 78), new Vector2(760, 44), MissionHudStyle.PanelSoft);
            _feedback = MissionHudStyle.Label(_tipPlate.transform, "Feedback", font, MissionHudStyle.Center,
                Vector2.zero, new Vector2(730, 40), 17, MissionHudStyle.Paper, TextAnchor.MiddleCenter);
            _tipPlate.gameObject.SetActive(false);
        }

        private void OnEnable() { _interactor.InteractionPerformed += OnInteracted; }
        private void OnDisable()
        {
            if (_interactor != null) _interactor.InteractionPerformed -= OnInteracted;
            if (_canvas != null) _canvas.enabled = false;
        }
        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void OnInteracted(IInteractable target)
        {
            if (target is BankSecuritySwitch) return;
            if (target is PrototypeInteractable)
                _feedback.text = "Inspeccionado: " + target.DisplayName;
            else if (target is LootItem)
                _feedback.text = "Recogido: " + target.DisplayName;
            else if (target is ExtractionPoint point)
            {
                var mission = point.Mission;
                if (mission != null && mission.Phase == MissionPhase.Won)
                    _feedback.text = "Evacuación confirmada";
                else if (mission != null)
                    _feedback.text = "Expediente asegurado (" + mission.DepositedCount + "/" + mission.RequiredLoot + ")";
                else
                    _feedback.text = "Acción en extracción";
            }
            else
                _feedback.text = "Acción completada: " + target.DisplayName;
            _feedbackUntil = Time.unscaledTime + 2.4f;
            LayoutTip(_tipPlate, _feedback);
        }

        private void LateUpdate()
        {
            bool visible = _interactor != null && _interactor.CanInteractNow;
            _canvas.enabled = visible;
            if (!visible) return;

            // Crosshair stays a simple center dot.
            _reticle.enabled = true;
            _reticle.color = MissionHudStyle.Paper;

            var kind = _interactor.ActiveHoldKind;
            string prompt = !string.IsNullOrEmpty(_interactor.FocusPrompt)
                ? _interactor.FocusPrompt
                : (_interactor.FocusedInteractable != null ? _interactor.FocusedInteractable.Prompt : "");
            if (_prompt.text != prompt) _prompt.text = prompt;

            bool showAction = kind == InteractHoldKind.Use || kind == InteractHoldKind.Pickup || kind == InteractHoldKind.Drop;
            _disc.enabled = showAction;
            _icon.enabled = showAction;
            _promptPlate.gameObject.SetActive(showAction && !string.IsNullOrEmpty(prompt));
            if (showAction)
            {
                _icon.sprite = kind switch
                {
                    InteractHoldKind.Pickup => MissionHudStyle.IconPickup(),
                    InteractHoldKind.Drop => MissionHudStyle.IconDrop(),
                    _ => MissionHudStyle.IconUse()
                };
                float width = Mathf.Clamp(28f + _prompt.preferredWidth, 140f, 560f);
                _promptPlate.rectTransform.sizeDelta = new Vector2(width, 34f);
                _prompt.rectTransform.sizeDelta = new Vector2(width - 16f, 30f);
            }

            bool holding = (kind == InteractHoldKind.Pickup || kind == InteractHoldKind.Drop) && _interactor.HoldProgress > 0f;
            _holdRing.enabled = holding || kind == InteractHoldKind.Pickup || kind == InteractHoldKind.Drop;
            if (_holdRing.enabled)
            {
                _holdRing.color = new Color(1f, 1f, 1f, holding ? .95f : .2f);
                _holdRing.fillAmount = kind == InteractHoldKind.Use ? 0f : Mathf.Clamp01(_interactor.HoldProgress);
            }

            if (Time.unscaledTime >= _feedbackUntil && _feedback.text.Length > 0)
            {
                _feedback.text = "";
                _tipPlate.gameObject.SetActive(false);
            }
            else if (_feedback.text.Length > 0)
                LayoutTip(_tipPlate, _feedback);
        }

        static void LayoutTip(Image plate, Text label)
        {
            bool show = !string.IsNullOrEmpty(label.text);
            plate.gameObject.SetActive(show);
            if (!show) return;
            float width = Mathf.Clamp(36f + label.preferredWidth, 280f, 920f);
            plate.rectTransform.sizeDelta = new Vector2(width, 44f);
            label.rectTransform.sizeDelta = new Vector2(width - 30f, 40f);
        }
    }
}
