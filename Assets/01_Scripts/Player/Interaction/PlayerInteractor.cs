using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OperationHeist.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(FpsController)), DefaultExecutionOrder(100)]
    public class PlayerInteractor : MonoBehaviour
    {
        public const float PickupHoldSeconds = 2f;
        public const float DropHoldSeconds = 3.5f;

        [SerializeField, Range(0.1f, 5f)] private float maxDistance = 2.5f;
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private readonly Collider[] _originHits = new Collider[16];
        private FpsController _controller;
        private LootCarrier _carrier;
        private InputAction _interact;
        private MonoBehaviour _target;
        private float _holdSeconds;
        private InteractHoldKind _holdKind;

        public float MaxDistance { get => maxDistance; set => maxDistance = Mathf.Clamp(value, 0.1f, 5f); }
        public IInteractable FocusedInteractable => _target != null ? _target as IInteractable : null;
        public PrototypeInteractable CurrentTarget => FocusedInteractable as PrototypeInteractable;
        public bool CanInteractNow => IsLocalPlayerActive && _controller.GameplayInputEnabled && _controller.IsCursorCaptured && HasApplicationFocus;
        public InteractHoldKind ActiveHoldKind => _holdKind;
        public float HoldProgress { get; private set; }
        public string FocusPrompt { get; private set; } = "";
        protected virtual bool HasApplicationFocus => Application.isFocused;
        public event Action<IInteractable> TargetChanged;
        public event Action<IInteractable> InteractionPerformed;

        private bool IsLocalPlayerActive => isActiveAndEnabled && _controller != null &&
            _controller.isActiveAndEnabled && _controller.HasLocalControl &&
            _controller.PlayerCamera != null && _controller.PlayerCamera.isActiveAndEnabled;

        private void Awake()
        {
            _controller = GetComponent<FpsController>();
            _carrier = GetComponent<LootCarrier>();
            maxDistance = Mathf.Clamp(maxDistance, 0.1f, 5f);
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        }

        private void Update()
        {
            if (!CanInteractNow)
            {
                _interact.Disable();
                SetTarget(null);
                ClearHold();
                FocusPrompt = "";
                return;
            }
            if (!_interact.enabled) _interact.Enable();
            RefreshTarget();
            TickHold();
        }

        private void OnDisable()
        {
            _interact?.Disable();
            SetTarget(null);
            ClearHold();
            FocusPrompt = "";
        }

        private void OnDestroy() { _interact?.Dispose(); }

        /// <summary>Geometry query, independent of OS focus for deterministic tests and presentation.</summary>
        public bool RefreshTarget()
        {
            if (!IsLocalPlayerActive) { SetTarget(null); return false; }
            var cameraTransform = _controller.PlayerCamera.transform;
            var origin = cameraTransform.position;
            int overlaps = Physics.OverlapSphereNonAlloc(origin, 0.01f, _originHits, ~0, QueryTriggerInteraction.Ignore);
            if (overlaps == _originHits.Length) { SetTarget(null); return false; }
            for (int i = 0; i < overlaps; i++)
                if (_originHits[i] != null && !IsOwnCollider(_originHits[i])) { SetTarget(null); return false; }

            int count = Physics.RaycastNonAlloc(origin, cameraTransform.forward, _hits, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
            if (count == _hits.Length) { SetTarget(null); return false; }
            Collider nearest = null;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (IsOwnCollider(_hits[i].collider) || _hits[i].distance >= distance) continue;
                nearest = _hits[i].collider;
                distance = _hits[i].distance;
            }
            var interactable = nearest != null ? nearest.GetComponentInParent<IInteractable>() : null;
            var behaviour = interactable as MonoBehaviour;
            SetTarget(behaviour != null && behaviour.isActiveAndEnabled ? behaviour : null);
            return _target != null;
        }

        public bool CanInteractWith(IInteractable target)
        {
            return CanInteractNow && target != null && RefreshTarget() && ReferenceEquals(FocusedInteractable, target);
        }

        /// <summary>Programmatic instant interact for tests and systems. Input path uses hold rules.</summary>
        public bool TryInteract()
        {
            if (!CanInteractNow) { SetTarget(null); return false; }
            if (!RefreshTarget()) return false;
            var target = FocusedInteractable;
            if (target == null || !target.TryInteract(this)) return false;
            InteractionPerformed?.Invoke(target);
            ClearHold();
            return true;
        }

        void TickHold()
        {
            var focused = FocusedInteractable;
            bool carrying = _carrier != null && _carrier.IsCarrying;
            bool useTarget = focused != null && focused.CanInteract(this) && focused is not LootItem;
            bool pickupTarget = focused is LootItem loot && loot.CanInteract(this);

            if (useTarget)
            {
                FocusPrompt = focused.Prompt;
                if (_holdKind != InteractHoldKind.Use) ClearHold();
                _holdKind = InteractHoldKind.Use;
                HoldProgress = 0f;
                if (_interact.WasPressedThisFrame() && focused.TryInteract(this))
                    InteractionPerformed?.Invoke(focused);
                return;
            }

            if (pickupTarget)
            {
                FocusPrompt = focused.Prompt;
                if (_holdKind != InteractHoldKind.Pickup)
                {
                    _holdSeconds = 0f;
                    HoldProgress = 0f;
                }
                _holdKind = InteractHoldKind.Pickup;
                if (_interact.IsPressed())
                {
                    _holdSeconds += Time.deltaTime;
                    HoldProgress = Mathf.Clamp01(_holdSeconds / PickupHoldSeconds);
                    if (_holdSeconds >= PickupHoldSeconds && focused.TryInteract(this))
                    {
                        InteractionPerformed?.Invoke(focused);
                        ClearHold();
                    }
                }
                else
                {
                    _holdSeconds = 0f;
                    HoldProgress = 0f;
                }
                return;
            }

            if (carrying)
            {
                FocusPrompt = "[E] Mantén para soltar la carga";
                if (_holdKind != InteractHoldKind.Drop)
                {
                    _holdSeconds = 0f;
                    HoldProgress = 0f;
                }
                _holdKind = InteractHoldKind.Drop;
                if (_interact.IsPressed())
                {
                    _holdSeconds += Time.deltaTime;
                    HoldProgress = Mathf.Clamp01(_holdSeconds / DropHoldSeconds);
                    if (_holdSeconds >= DropHoldSeconds && _carrier.TryDrop())
                        ClearHold();
                }
                else
                {
                    _holdSeconds = 0f;
                    HoldProgress = 0f;
                }
                return;
            }

            FocusPrompt = focused != null ? focused.Prompt : "";
            ClearHold();
        }

        void ClearHold()
        {
            _holdSeconds = 0f;
            HoldProgress = 0f;
            _holdKind = InteractHoldKind.None;
        }

        private bool IsOwnCollider(Collider collider)
        {
            return collider != null && (collider.transform == transform || collider.transform.IsChildOf(transform));
        }

        private void SetTarget(MonoBehaviour target)
        {
            if (ReferenceEquals(_target, target)) return;
            _target = target;
            ClearHold();
            TargetChanged?.Invoke(FocusedInteractable);
        }
    }
}
