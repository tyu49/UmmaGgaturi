using System.Collections.Generic;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Player;
using TYU.Script.Virtual_OS.Application;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TYU.Script.Module
{
    /// <summary>
    /// 창이 열려 있는 동안 OS 마우스 커서를 가상 OS(작업표시줄 포함) 영역 안으로 가두는 컴포넌트입니다.
    /// 다중 창 소유권 경합, Disable Domain Reload 정적 잔류, 전투 중 PlayerAgent 커서 워프 충돌을 모두 방어합니다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WindowCursorConfinement : MonoBehaviour
    {
        private const float WarpEpsilonSqr = 0.25f;

        private static readonly List<WindowCursorConfinement> Registered = new();
        private static WindowCursorConfinement _owner;
        private static PlayerAgent _cachedPlayer;
        private static int _playerLookupFrame = -1;

        [Tooltip("비워 두면 가상 OS 전체 영역(ApplicationManager의 WindowCanvas 부모 = 작업표시줄 포함)을 자동으로 사용합니다.")]
        [SerializeField] private RectTransform confinementBounds;
        [Tooltip("true이면 전투(PlayerAgent 활성) 중에는 PlayerAgent·WindowCursor에 커서 제어를 양보합니다.")]
        [SerializeField] private bool yieldDuringCombat = true;

        private AbstractWindow _window;
        private RectTransform _resolvedBounds;
        private Canvas _rootCanvas;
        private readonly Vector3[] _corners = new Vector3[4];
        private bool _changedLockState;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Registered.Clear();
            _owner = null;
            _cachedPlayer = null;
            _playerLookupFrame = -1;
        }

        private void Awake()
        {
            _window = GetComponent<AbstractWindow>();
            ResolveBounds();
        }

        private void OnEnable()
        {
            // AbstractWindow.CloseWindow()에서 월드 Z=0으로 설정되어 localPosition.z가 크게 틀어지는 현상을 복구합니다.
            var lp = transform.localPosition;
            if (Mathf.Abs(lp.z) > 0.01f)
                transform.localPosition = new Vector3(lp.x, lp.y, 0f);

            if (!Registered.Contains(this))
                Registered.Add(this);
            ResolveBounds();
        }

        private void OnTransformParentChanged() => ResolveBounds();

        private void ResolveBounds()
        {
            if (confinementBounds != null)
            {
                _resolvedBounds = confinementBounds;
                _rootCanvas = confinementBounds.GetComponentInParent<Canvas>()?.rootCanvas;
                return;
            }

            // Windows 캔버스는 하단 TaskBar 50px가 제외되어 있으므로, 부모인 Virtaul OS 전체 영역을 우선 사용합니다.
            var appMgr = ApplicationManager.Instance;
            if (appMgr != null && appMgr.WindowCanvas != null)
            {
                var windowCanvasTr = appMgr.WindowCanvas.transform;
                if (transform.IsChildOf(windowCanvasTr) && windowCanvasTr.parent is RectTransform virtualOsRect)
                {
                    _resolvedBounds = virtualOsRect;
                    _rootCanvas = appMgr.WindowCanvas.rootCanvas;
                    return;
                }
            }

            var parentCanvas = transform.parent != null ? transform.parent.GetComponentInParent<Canvas>(true) : null;
            _rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            _resolvedBounds = _rootCanvas != null ? _rootCanvas.transform as RectTransform : null;
        }

        private void LateUpdate()
        {
            var mouse = Mouse.current;
            if (!IsEligible(mouse) || !TryGetScreenBounds(out var bounds))
            {
                ReleaseCursor();
                return;
            }

            // 결정론적 소유권 관리: 기존 소유자가 무효하거나 더 앞쪽 창이 활성화되면 소유권을 갱신합니다.
            var preferred = PickOwner();
            if (preferred != this)
            {
                if (_owner == this)
                    ReleaseCursor();
                return;
            }

            if (_owner != this)
            {
                if (_owner != null)
                    _owner.ReleaseCursor();
                _owner = this;
                if (Cursor.lockState == CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.Confined;
                    _changedLockState = true;
                }
            }

            Vector2 position = mouse.position.ReadValue();
            Vector2 confined = Vector2.Max(bounds.min, Vector2.Min(position, bounds.max));
            // 0.5px 이상 벗어난 경우에만 워프해 경계 떨림(jitter)을 방지합니다.
            if ((position - confined).sqrMagnitude > WarpEpsilonSqr)
                mouse.WarpCursorPosition(confined);
        }

        private bool IsEligible(Mouse mouse)
        {
            if (!isActiveAndEnabled || mouse == null || !UnityEngine.Application.isFocused)
                return false;

            if (Cursor.lockState == CursorLockMode.Locked)
                return false;

            if (_window != null && (!_window.isActiveAndEnabled || !_window.IsOpen))
                return false;

            if (yieldDuringCombat && IsCombatActive())
                return false;

            return true;
        }

        private static bool IsCombatActive()
        {
            if (_playerLookupFrame != Time.frameCount)
            {
                _playerLookupFrame = Time.frameCount;
                if (_cachedPlayer == null || !_cachedPlayer.gameObject.activeInHierarchy)
                    _cachedPlayer = FindAnyObjectByType<PlayerAgent>();
            }

            return _cachedPlayer != null
                && _cachedPlayer.isActiveAndEnabled
                && !_cachedPlayer.IsDead
                && !_cachedPlayer.InputLocked;
        }

        private static WindowCursorConfinement PickOwner()
        {
            WindowCursorConfinement best = null;
            int bestSibling = int.MinValue;
            var mouse = Mouse.current;

            for (int i = Registered.Count - 1; i >= 0; i--)
            {
                var item = Registered[i];
                if (item == null)
                {
                    Registered.RemoveAt(i);
                    continue;
                }

                if (!item.IsEligible(mouse))
                    continue;

                int sibling = item.transform.GetSiblingIndex();
                if (best == null || sibling > bestSibling)
                {
                    best = item;
                    bestSibling = sibling;
                }
            }

            return best;
        }

        private bool TryGetScreenBounds(out Rect bounds)
        {
            bounds = default;
            if (_resolvedBounds == null || !_resolvedBounds.gameObject.activeInHierarchy)
                ResolveBounds();

            if (_resolvedBounds == null || _rootCanvas == null || !_rootCanvas.isActiveAndEnabled)
                return false;

            var camera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera;
            if (_rootCanvas.renderMode == RenderMode.WorldSpace && camera == null)
                camera = Camera.main;

            _resolvedBounds.GetWorldCorners(_corners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
            var max = min;
            for (int i = 1; i < _corners.Length; i++)
            {
                var corner = RectTransformUtility.WorldToScreenPoint(camera, _corners[i]);
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }

            Rect viewport = camera != null ? camera.pixelRect : _rootCanvas.pixelRect;
            min = Vector2.Max(min, viewport.min);
            max = Vector2.Min(max, viewport.max);
            if (max.x - min.x < 1f || max.y - min.y < 1f)
                return false;

            bounds = Rect.MinMaxRect(min.x, min.y, max.x - 1f, max.y - 1f);
            return true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ReleaseCursor();
        }

        private void OnDisable()
        {
            Registered.Remove(this);
            ReleaseCursor();
        }

        private void OnDestroy()
        {
            Registered.Remove(this);
            ReleaseCursor();
        }

        private void ReleaseCursor()
        {
            if (_owner != this)
                return;

            if (_changedLockState && Cursor.lockState == CursorLockMode.Confined)
                Cursor.lockState = CursorLockMode.None;

            _changedLockState = false;
            _owner = null;
        }
    }
}
