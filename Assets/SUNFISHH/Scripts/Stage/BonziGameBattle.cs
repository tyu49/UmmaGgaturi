using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using PrimeTween;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Stage
{
    public sealed class BonziGameBattle : MonoBehaviour
    {
        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private CanvasScaler desktopScaler;
        [SerializeField] private CanvasGroup desktop;
        [SerializeField] private GameObject[] desktopWindowRoots;
        [SerializeField] private GameObject battleTemplate;
        [SerializeField] private EventChannelSO channel;
        [SerializeField] private int stage = 2;

        private readonly List<GameObject> _suspendedWindowRoots = new();
        private readonly List<GameObject> _detachedSystems = new();
        private GameObject _battle;
        private StageFlow _flow;
        private GameObject _poolRoot;
        private AbstractWindow _maximizedDesktopWindow;
        private GameObject _selection;
        private Coroutine _finish;
        private bool _inBattle;
        private bool _cleared;
        private bool _cursorVisible;
        private bool _desktopInteractable;
        private bool _desktopBlocksRaycasts;
        private float _desktopAlpha;
        private RenderMode _renderMode;
        private BonziPresenter _presenter;

        private void OnEnable()
        {
            if (channel != null) channel.AddListener<FirstStageBattle>(BeginBattle);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
        }

        private void OnDisable()
        {
            if (channel != null) channel.RemoveListener<FirstStageBattle>(BeginBattle);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            if (_finish != null) StopCoroutine(_finish);
            _finish = null;
            if (_inBattle) RestoreDesktop();
        }

        private void Start()
        {
            _presenter = BonziPresenter.Attach();
        }

        private void LateUpdate()
        {
            if (_inBattle && _finish == null && (_battle == null || !_battle.activeSelf)) RestoreDesktop();
        }

        private void BeginBattle(FirstStageBattle e)
        {
            if (_inBattle || _cleared || battleTemplate == null) return;

            if (_presenter == null) _presenter = BonziPresenter.Attach();
            if (_presenter != null) _presenter.Hide();

            _cursorVisible = Cursor.visible;
            _selection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            EventSystem.current?.SetSelectedGameObject(null);
            _desktopAlpha = desktop.alpha;
            _desktopInteractable = desktop.interactable;
            _desktopBlocksRaycasts = desktop.blocksRaycasts;
            desktop.alpha = 0f;
            desktop.interactable = false;
            desktop.blocksRaycasts = false;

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

            _renderMode = desktopCanvas.renderMode;
            if (desktopScaler != null) desktopScaler.enabled = true;
            desktopCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.ForceUpdateCanvases();

            if (desktopCanvas.transform.Find("PoolObj") == null)
            {
                _poolRoot = new GameObject("PoolObj", typeof(RectTransform));
                _poolRoot.transform.SetParent(desktopCanvas.transform, false);
            }

            _battle = Instantiate(battleTemplate, desktopCanvas.transform);
            _battle.name = "Bonzi Battle";
            _battle.SetActive(false);
            _inBattle = true;

            _detachedSystems.Clear();
            var toDetach = new List<Transform>();
            for (int i = 0; i < _battle.transform.childCount; i++)
            {
                var child = _battle.transform.GetChild(i);
                if (child is not RectTransform) toDetach.Add(child);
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
                (isCoreFx ? coreFxSystems : otherSystems).Add((child.gameObject, wasActive));
            }

            foreach (var (obj, wasActive) in coreFxSystems)
                if (wasActive) obj.SetActive(true);

            var battleHud = _battle.transform.Find("BattleHUD");
            if (battleHud != null && battleHud.GetComponent<BattleHudProximityFader>() == null)
                battleHud.gameObject.AddComponent<BattleHudProximityFader>();

            _battle.SetActive(true);

            foreach (var (obj, wasActive) in otherSystems)
            {
                if (wasActive) obj.SetActive(true);
                if (_flow == null) _flow = obj.GetComponentInChildren<StageFlow>(true);
            }
            if (_flow == null) _flow = _battle.GetComponentInChildren<StageFlow>(true);

            var defeat = FindAnyObjectByType<Stage2DefeatHandler>(FindObjectsInactive.Include);
            if (defeat != null) defeat.SetActiveBattleRoot(_battle);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (result.Stage != stage || !_inBattle || _finish != null || !result.IsClear) return;

            _cleared = true;
            _finish = StartCoroutine(FinishBattle());
        }

        private IEnumerator FinishBattle()
        {
            yield return null;
            RestoreDesktop();
            SoundManager.Play(SoundType.StageClear);
            _finish = null;
            EventBus<CloudNoticeEvent>.Publish(new CloudNoticeEvent(stage));
        }

        private void RestoreDesktop()
        {
            _inBattle = false;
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
                if (EffectManager.instance != null && sys == EffectManager.instance.gameObject) continue;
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
                if (root != null) root.SetActive(true);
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
