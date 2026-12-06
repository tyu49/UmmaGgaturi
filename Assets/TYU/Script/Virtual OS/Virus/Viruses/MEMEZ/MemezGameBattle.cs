using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using PrimeTween;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezGameBattle : MonoBehaviour, IStageDefeatHandler
    {
        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private CanvasScaler desktopScaler;
        [SerializeField] private CanvasGroup desktop;
        [SerializeField] private GameObject[] desktopWindowRoots;
        [SerializeField] private GameObject battleTemplate;
        [SerializeField] private EventChannelSO firstBattle;

        private readonly List<GameObject> _suspendedWindowRoots = new();
        private readonly List<GameObject> _detachedSystems = new();
        private GameObject _battle;
        private StageFlow _flow;
        private GameObject _poolRoot;
        private AbstractWindow _maximizedDesktopWindow;
        private GameObject _selection;
        private Coroutine _finish;
        private bool _cleared;
        private bool _cursorVisible;
        private bool _desktopInteractable;
        private bool _desktopBlocksRaycasts;
        private float _desktopAlpha;
        private RenderMode _renderMode;

        public int StageNumber => 1;
        public bool CanHandleDefeat => _battle != null && !_cleared;

        private void OnEnable()
        {
            EventBus<MEMEZBattleReady>.Subscribe(BeginBattle);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
            CombatDefeatCoordinator.Register(this);
        }

        private void OnDisable()
        {
            EventBus<MEMEZBattleReady>.Unsubscribe(BeginBattle);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            CombatDefeatCoordinator.Unregister(this);
            if (_finish != null) StopCoroutine(_finish);
            _finish = null;
            if (_battle != null) RestoreDesktop(resetToGameStart: false);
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

            // Screen Space - Overlay로 전환하되 CanvasScaler(1920x1080)를 유지해 모든 해상도에서 전투창·HUD 비율을 보존합니다.
            _renderMode = desktopCanvas.renderMode;
            if (desktopScaler != null)
                desktopScaler.enabled = true;
            desktopCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.ForceUpdateCanvases();

            // PoolContainer puts its pools directly under the root canvas.
            if (desktopCanvas.transform.Find("PoolObj") == null)
            {
                _poolRoot = new GameObject("PoolObj", typeof(RectTransform));
                _poolRoot.transform.SetParent(desktopCanvas.transform, false);
            }

            // 비활성 상태로 복제한 뒤, UIEffectCamera·EffectPoolManager·EffectManager 등 비-UI 시스템을
            // CombatSYS와 동일하게 씬 루트로 분리해 중첩 Canvas 찌그러짐 및 DontDestroyOnLoad 경고를 차단합니다.
            _battle = Instantiate(battleTemplate, desktopCanvas.transform);
            _battle.name = "MEMEZ Battle";
            _battle.SetActive(false);

            _detachedSystems.Clear();
            var toDetach = new List<Transform>();
            for (int i = 0; i < _battle.transform.childCount; i++)
            {
                var child = _battle.transform.GetChild(i);
                if (child is not RectTransform)
                    toDetach.Add(child);
            }

            var coreFxSystems = new List<(GameObject Obj, bool WasActive)>();
            var otherSystems = new List<(GameObject Obj, bool WasActive)>();
            foreach (var child in toDetach)
            {
                bool wasActive = child.gameObject.activeSelf;
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
                _detachedSystems.Add(child.gameObject);

                bool isCoreFx = child.GetComponent<UIEffectCamera>() != null
                    || child.GetComponent<EffectPoolManager>() != null
                    || child.GetComponent<EffectManager>() != null;
                if (isCoreFx)
                    coreFxSystems.Add((child.gameObject, wasActive));
                else
                    otherSystems.Add((child.gameObject, wasActive));
            }

            // UIEffectCamera / EffectPoolManager / EffectManager를 먼저 활성화해 무기·적 이펙트 참조를 보장합니다.
            foreach (var (obj, wasActive) in coreFxSystems)
            {
                if (wasActive)
                    obj.SetActive(true);
            }

            // 전투 HUD에 플레이어/마우스 근접 시 투명도 0.2 처리를 자동 적용합니다.
            var battleHud = _battle.transform.Find("BattleHUD");
            if (battleHud != null && battleHud.GetComponent<BattleHudProximityFader>() == null)
                battleHud.gameObject.AddComponent<BattleHudProximityFader>();

            _battle.SetActive(true);

            foreach (var (obj, wasActive) in otherSystems)
            {
                if (wasActive)
                    obj.SetActive(true);
                if (_flow == null)
                    _flow = obj.GetComponentInChildren<StageFlow>(true);
            }

            if (_flow == null)
                _flow = _battle.GetComponentInChildren<StageFlow>(true);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (result.Stage != 1 || _battle == null || _finish != null) return;

            // 패배(IsClear == false)는 CombatDefeatCoordinator가 3초 암전 후 RestorePreBattleState()로 처리합니다.
            if (!result.IsClear) return;

            _cleared = true;
            _finish = StartCoroutine(FinishBattle());
        }

        public void OnDefeatStarted()
        {
            if (_battle != null)
            {
                var player = _battle.GetComponentInChildren<PlayerAgent>(true);
                if (player != null)
                    player.InputLocked = true;
            }

            if (_flow != null && _flow.Boss is IStageBoss boss)
                boss.End();
        }

        public void RestorePreBattleState()
        {
            if (_battle == null)
                return;

            RestoreDesktop(resetToGameStart: true);
        }

        private IEnumerator FinishBattle()
        {
            // Let the chat and upgrade listeners consume the result while the round is still alive.
            yield return null;
            RestoreDesktop(resetToGameStart: false);
            SoundManager.Play(SoundType.StageClear);
            _finish = null;
            firstBattle.RaiseEvent(new FirstStageBattleEnd());
        }

        private void RestoreDesktop(bool resetToGameStart)
        {
            if (!_cleared && _flow != null && _flow.Boss is IStageBoss boss) boss.End();
            if (EffectManager.instance != null) EffectManager.instance.ResetPixel();
            if (_battle != null)
            {
                foreach (var pulse in _battle.GetComponentsInChildren<RingPulse>(true))
                    Tween.StopAll(pulse);
                foreach (var window in _battle.GetComponentsInChildren<AbstractWindow>(true))
                    Tween.StopAll(window.transform);
                _battle.SetActive(false);
                Destroy(_battle);
                _battle = null;
            }

            for (int i = _detachedSystems.Count - 1; i >= 0; i--)
            {
                var sys = _detachedSystems[i];
                if (sys == null) continue;
                // EffectManager 싱글톤은 DontDestroyOnLoad로 유지되므로 중복 파괴하지 않습니다.
                if (EffectManager.instance != null && sys == EffectManager.instance.gameObject)
                    continue;
                sys.SetActive(false);
                Destroy(sys);
            }
            _detachedSystems.Clear();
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
            foreach (var root in _suspendedWindowRoots)
            {
                if (root != null) root.SetActive(true);
            }
            _suspendedWindowRoots.Clear();

            desktop.alpha = _desktopAlpha;
            desktop.interactable = _desktopInteractable;
            desktop.blocksRaycasts = _desktopBlocksRaycasts;

            if (resetToGameStart)
            {
                // 1스테이지 패배 시 게임 시작 직후 상태(설치 앱 롤백, 열린 창 닫기, 위험도 초기화, 까투리톡 첫 메시지)로 복원합니다.
                _maximizedDesktopWindow = null;
                ApplicationManager.Instance?.RestoreAppsToCheckpoint(0);
                foreach (var window in desktop.GetComponentsInChildren<AbstractWindow>(true))
                {
                    if (window != null && window.IsOpen)
                        window.CloseWindow();
                }

                VirusManager.Instance?.ResetAllVirusDanger();
                foreach (var chat in desktop.GetComponentsInChildren<GgaturiTokController>(true))
                    chat.ResetToInitialMessage();

                _selection = null;
                Cursor.visible = true;
                return;
            }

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
