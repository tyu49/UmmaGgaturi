using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using PrimeTween;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezGameBattle : MonoBehaviour
    {
        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private CanvasScaler desktopScaler;
        [SerializeField] private CanvasGroup desktop;
        [SerializeField] private GameObject[] desktopWindowRoots;
        [SerializeField] private GameObject battleTemplate;
        [SerializeField] private EventChannelSO firstBattle;

        private readonly List<GameObject> _suspendedWindowRoots = new();
        private GameObject _battle;
        private StageFlow _flow;
        private GameObject _poolRoot;
        private AbstractWindow _maximizedDesktopWindow;
        private GameObject _selection;
        private Coroutine _finish;
        private bool _cleared;
        private bool _cursorVisible;
        private bool _scalerEnabled;
        private bool _desktopInteractable;
        private bool _desktopBlocksRaycasts;
        private float _desktopAlpha;
        private float _canvasScale;
        private RenderMode _renderMode;

        private void OnEnable()
        {
            EventBus<MEMEZBattleReady>.Subscribe(BeginBattle);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
        }

        private void OnDisable()
        {
            EventBus<MEMEZBattleReady>.Unsubscribe(BeginBattle);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            if (_finish != null) StopCoroutine(_finish);
            _finish = null;
            if (_battle != null) RestoreDesktop();
        }

        private void BeginBattle(MEMEZBattleReady ready)
        {
            if (_battle != null || _cleared) return;

            _cursorVisible = Cursor.visible;
            _selection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            EventSystem.current?.SetSelectedGameObject(null);
            _desktopAlpha = desktop.alpha;
            _desktopInteractable = desktop.interactable;
            _desktopBlocksRaycasts = desktop.blocksRaycasts;
            desktop.alpha = 0f;
            desktop.interactable = false;
            desktop.blocksRaycasts = false;

            // A maximized desktop window would override PlayerAgent's combat movement ranges.
            foreach (var window in desktop.GetComponentsInChildren<AbstractWindow>())
            {
                if (!window.IsMax) continue;
                _maximizedDesktopWindow = window;
                window.MaxWindow();
                break;
            }

            foreach (var root in desktopWindowRoots)
            {
                if (root == null || !root.activeSelf) continue;
                _suspendedWindowRoots.Add(root);
                root.SetActive(false);
            }

            // CombatSYS uses one world unit per screen pixel for mouse movement and 2D hit tests.
            _renderMode = desktopCanvas.renderMode;
            _canvasScale = desktopCanvas.scaleFactor;
            _scalerEnabled = desktopScaler.enabled;
            desktopScaler.enabled = false;
            desktopCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            desktopCanvas.scaleFactor = 1f;
            Canvas.ForceUpdateCanvases();

            // PoolContainer puts its pools directly under the root canvas.
            if (desktopCanvas.transform.Find("PoolObj") == null)
            {
                _poolRoot = new GameObject("PoolObj", typeof(RectTransform));
                _poolRoot.transform.SetParent(desktopCanvas.transform, false);
            }

            _battle = Instantiate(battleTemplate, desktopCanvas.transform);
            _battle.name = "MEMEZ Battle";
            _flow = _battle.GetComponentInChildren<StageFlow>(true);
            _battle.SetActive(true);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (result.Stage != 1 || _battle == null || _finish != null) return;

            _cleared = result.IsClear;
            _finish = StartCoroutine(FinishBattle());
        }

        private IEnumerator FinishBattle()
        {
            // Let the chat and upgrade listeners consume the result while the round is still alive.
            yield return null;
            RestoreDesktop();
            _finish = null;
            firstBattle.RaiseEvent(new FirstStageBattleEnd());
        }

        private void RestoreDesktop()
        {
            if (!_cleared && _flow.Boss is IStageBoss boss) boss.End();
            if (EffectManager.instance != null) EffectManager.instance.ResetPixel();
            foreach (var pulse in _battle.GetComponentsInChildren<RingPulse>(true))
                Tween.StopAll(pulse);
            _battle.SetActive(false);
            Destroy(_battle);
            _battle = null;
            _flow = null;
            if (_poolRoot != null)
            {
                foreach (var text in _poolRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
                    Tween.StopAll(text);
                _poolRoot.SetActive(false);
                Destroy(_poolRoot);
                _poolRoot = null;
            }

            desktopCanvas.renderMode = _renderMode;
            desktopCanvas.scaleFactor = _canvasScale;
            desktopScaler.enabled = _scalerEnabled;
            foreach (var root in _suspendedWindowRoots)
            {
                if (root != null) root.SetActive(true);
            }
            _suspendedWindowRoots.Clear();

            desktop.alpha = _desktopAlpha;
            desktop.interactable = _desktopInteractable;
            desktop.blocksRaycasts = _desktopBlocksRaycasts;
            if (_maximizedDesktopWindow != null && _maximizedDesktopWindow.IsOpen && !_maximizedDesktopWindow.IsMax)
                _maximizedDesktopWindow.MaxWindow();
            _maximizedDesktopWindow = null;
            if (_selection != null && _selection.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(_selection);
            _selection = null;
            Cursor.visible = _cursorVisible;
        }
    }
}
