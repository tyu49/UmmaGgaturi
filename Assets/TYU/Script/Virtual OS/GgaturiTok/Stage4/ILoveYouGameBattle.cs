using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using PrimeTween;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script.Virtual_OS.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    /// <summary>
    /// ForthStageSequence 연출 완료(ILoveYouBattleReady) 시 CombatSYS 규격 플레이어와 Boss_ILOVEYOU 전투를 실행합니다.
    /// 승리 시 ForthStageSequence의 복구 연출로 연결하고, 패배 시 CombatDefeatCoordinator를 통해 3초 암전 후 복원합니다.
    /// </summary>
    public sealed class ILoveYouGameBattle : MonoBehaviour, IStageDefeatHandler
    {
        private const int Stage = 4;

        private static readonly FieldInfo PlayerMoveRangeField =
            typeof(PlayerAgent).GetField("_moveRange", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo StageCombatStageField =
            typeof(StageCombat).GetField("stage", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FxCamOverlayShaderField =
            typeof(UIEffectCamera).GetField("overlayShader", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FxCamSortingOrderField =
            typeof(UIEffectCamera).GetField("sortingOrder", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FxPoolPrewarmField =
            typeof(EffectPoolManager).GetField("prewarmEffects", BindingFlags.Instance | BindingFlags.NonPublic);

        private static ILoveYouGameBattle _activeInstance;

        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private CanvasScaler desktopScaler;
        [SerializeField] private Boss_ILOVEYOU bossPrefab;
        [SerializeField] private PlayerAgent playerTemplate;
        [SerializeField] private GameObject battleHudPrefab;

        [Header("On-Demand FX Systems (GameScene 공존용)")]
        [SerializeField] private Shader fxOverlayShader;
        [SerializeField] private EffectPlayer[] prewarmEffects;

        private RectTransform _battleLayer;
        private GameObject _hudObj;
        private GameObject _stageCombatObj;
        private GameObject _poolRoot;
        private GameObject _spawnedFxCameraObj;
        private GameObject _spawnedEffectPoolObj;
        private Boss_ILOVEYOU _boss;
        private PlayerAgent _player;
        private ILoveYouBattleReady _activeReady;
        private Coroutine _finish;
        private RenderMode _previousRenderMode;
        private bool _previousCursorVisibility;
        private bool _cleared;
        private Vector2Int _lastScreenSize;
        private Rect _lastBattleAreaRect;

        public static bool HasActiveBattle => _activeInstance != null && _activeInstance._battleLayer != null;

        public int StageNumber => Stage;
        public bool CanHandleDefeat => _battleLayer != null && !_cleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _activeInstance = null;

        private void OnEnable()
        {
            EventBus<ILoveYouBattleReady>.Subscribe(BeginBattle);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
            CombatDefeatCoordinator.Register(this);
        }

        private void OnDisable()
        {
            EventBus<ILoveYouBattleReady>.Unsubscribe(BeginBattle);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            CombatDefeatCoordinator.Unregister(this);
            if (_finish != null)
            {
                StopCoroutine(_finish);
                _finish = null;
            }

            if (_battleLayer != null)
                CleanupBattle(restoreSequenceOnDefeat: false);
        }

        private void LateUpdate()
        {
            if (_battleLayer == null || _activeReady == null || _activeReady.BattleArea == null)
                return;

            Rect currentRect = _activeReady.BattleArea.rect;
            if (_lastScreenSize.x != Screen.width || _lastScreenSize.y != Screen.height || currentRect != _lastBattleAreaRect)
            {
                _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
                _lastBattleAreaRect = currentRect;
                _activeReady.Chat?.SyncBattleRange();
            }
        }

        private void BeginBattle(ILoveYouBattleReady ready)
        {
            if (ready == null || ready.BattleRange == null || _battleLayer != null)
                return;

            if (desktopCanvas == null || bossPrefab == null || playerTemplate == null)
            {
                Debug.LogError("[ILoveYouGameBattle] desktopCanvas, bossPrefab, playerTemplate 참조를 확인하세요.", this);
                return;
            }

            _activeInstance = this;
            _activeReady = ready;
            _cleared = false;
            _previousCursorVisibility = Cursor.visible;

            // CombatSYS·UIEffectCamera·PlayerAgent와 동일한 Screen Space - Overlay 좌표계로 전환 (CanvasScaler 유지)
            _previousRenderMode = desktopCanvas.renderMode;
            if (desktopScaler != null)
                desktopScaler.enabled = true;
            desktopCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // AbstractWindow.CloseWindow()가 남긴 비정상 localPosition.z(-3102.9 등)가
            // ScreenSpaceOverlay Z 클리핑으로 까투리톡 창을 숨기는 현상을 원천 차단합니다.
            NormalizeTransformChainZ(ready.Chat != null ? ready.Chat.transform : null, desktopCanvas.transform);
            Canvas.ForceUpdateCanvases();

            ready.Chat?.SyncBattleRange();
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            _lastBattleAreaRect = ready.BattleArea != null ? ready.BattleArea.rect : default;

            if (desktopCanvas.transform.Find("PoolObj") == null)
            {
                _poolRoot = new GameObject("PoolObj", typeof(RectTransform));
                _poolRoot.layer = desktopCanvas.gameObject.layer;
                _poolRoot.transform.SetParent(desktopCanvas.transform, false);
            }

            // 0) 씬에 UIEffectCamera / EffectPoolManager가 없으면 전투 동안만 생성해 1·2스테이지와 싱글톤 충돌을 방지합니다.
            EnsureFxSystems();

            // 까투리톡 창(Virtaul OS)보다 항상 상위 형제인 전투 레이어를 생성해 창 가림을 원천 차단합니다.
            var layerGo = new GameObject("ILOVEYOU BattleLayer", typeof(RectTransform));
            layerGo.layer = desktopCanvas.gameObject.layer;
            _battleLayer = (RectTransform)layerGo.transform;
            _battleLayer.SetParent(desktopCanvas.transform, false);
            _battleLayer.anchorMin = Vector2.zero;
            _battleLayer.anchorMax = Vector2.one;
            _battleLayer.offsetMin = Vector2.zero;
            _battleLayer.offsetMax = Vector2.zero;
            _battleLayer.localPosition = Vector3.zero;
            _battleLayer.localScale = Vector3.one;
            _battleLayer.SetAsLastSibling();

            // 1) CombatSYS 규격 Player 생성: 비활성 복제 후 _moveRange에 까투리톡 Battle Range를 주입하고 활성화
            bool templateWasActive = playerTemplate.gameObject.activeSelf;
            playerTemplate.gameObject.SetActive(false);
            _player = Instantiate(playerTemplate, _battleLayer, false);
            _player.name = "Player";
            playerTemplate.gameObject.SetActive(templateWasActive);

            InjectPlayerMoveRange(_player, ready.BattleRange);

            // 2) Boss_ILOVEYOU 생성
            _boss = Instantiate(bossPrefab, _battleLayer, false);
            _boss.name = "Boss_ILOVEYOU";

            // 3) BattleHUD 생성 (BattleHUD.prefab은 독립 Root Overlay Canvas 프리팹이므로 씬 루트에 생성)
            if (battleHudPrefab != null)
            {
                _hudObj = Instantiate(battleHudPrefab);
                _hudObj.name = "BattleHUD_ILOVEYOU";
                if (_hudObj.TryGetComponent<Canvas>(out var hudCanvas))
                {
                    hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    hudCanvas.sortingOrder = 10;
                }
                if (_hudObj.TryGetComponent<CanvasScaler>(out var hudScaler))
                {
                    hudScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    hudScaler.referenceResolution = new Vector2(1920f, 1080f);
                    hudScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    hudScaler.matchWidthOrHeight = 0f;
                }
                // Stage 4에서도 HUD가 Virtaul OS 폭(1440x1080) 안에 정렬되도록 SafeFrame으로 감쌉니다.
                var safeFrameGo = new GameObject("VirtualOS_SafeFrame", typeof(RectTransform));
                safeFrameGo.layer = _hudObj.layer;
                var safeFrame = (RectTransform)safeFrameGo.transform;
                safeFrame.SetParent(_hudObj.transform, false);
                safeFrame.anchorMin = new Vector2(0.5f, 0.5f);
                safeFrame.anchorMax = new Vector2(0.5f, 0.5f);
                safeFrame.pivot = new Vector2(0.5f, 0.5f);
                safeFrame.sizeDelta = new Vector2(1440f, 1080f);
                safeFrame.anchoredPosition = Vector2.zero;
                safeFrame.localScale = Vector3.one;

                var existingChildren = new List<Transform>();
                for (int i = 0; i < _hudObj.transform.childCount; i++)
                {
                    var child = _hudObj.transform.GetChild(i);
                    if (child != safeFrame)
                        existingChildren.Add(child);
                }
                foreach (var child in existingChildren)
                    child.SetParent(safeFrame, false);

                // Stage 4에서는 위험도·경험치 바를 숨기고 BossHpBar를 우상단 최상단으로 배치합니다.
                var dangerBar = safeFrame.Find("VirusDangerBar");
                if (dangerBar != null)
                    dangerBar.gameObject.SetActive(false);
                var xpBar = safeFrame.Find("XpBar");
                if (xpBar != null)
                    xpBar.gameObject.SetActive(false);
                var bossHpBar = safeFrame.Find("BossHpBar") as RectTransform;
                if (bossHpBar != null)
                {
                    bossHpBar.anchoredPosition = new Vector2(bossHpBar.anchoredPosition.x, 0f);
                    var bossLabel = bossHpBar.Find("Label")?.GetComponent<TMP_Text>();
                    if (bossLabel != null)
                        bossLabel.text = "ILOVEYOU 감염도";
                }
                if (_hudObj.GetComponent<BattleHudProximityFader>() == null)
                    _hudObj.AddComponent<BattleHudProximityFader>();
            }

            // 4) Player 활성화 및 위치·정렬 보정 (보스·말풍선·분신 뒤로 가려져 사라지는 현상 및 창 전환 방지)
            _player.gameObject.SetActive(true);
            _player.LockWindowMove();
            _player.transform.SetAsLastSibling();
            if (_player.TryGetComponent<Canvas>(out var playerCanvas))
            {
                playerCanvas.overrideSorting = true;
                playerCanvas.sortingOrder = 2;
            }
            foreach (var weaponCanvas in _player.GetComponentsInChildren<Canvas>(true))
            {
                if (weaponCanvas == playerCanvas) continue;
                weaponCanvas.overrideSorting = true;
                weaponCanvas.sortingOrder = 3;
            }

            Rect arena = AbstractAgent.GetWorldRect(ready.BattleRange);
            _boss.SetPosition(new Vector2(arena.center.x, Mathf.Lerp(arena.yMin, arena.yMax, 0.72f)));
            _player.transform.position = new Vector3(arena.center.x, Mathf.Lerp(arena.yMin, arena.yMax, 0.28f), _battleLayer.position.z);

            // 5) StageCombat(stage = 4)를 씬 루트에 생성해 플레이어 사망·보스 격파 시 CombatEndEvent(4, ...) 발행 및 BossHpBar 연동
            _stageCombatObj = new GameObject("StageCombat_ILOVEYOU");
            var stageCombat = _stageCombatObj.AddComponent<StageCombat>();
            StageCombatStageField?.SetValue(stageCombat, Stage);
            stageCombat.SetBoss(_boss);

            Cursor.visible = false;
            if (!_boss.BeginBattle(ready.BattleRange, _player))
            {
                Debug.LogError("[ILoveYouGameBattle] Boss_ILOVEYOU.BeginBattle() 실패", this);
                CleanupBattle(restoreSequenceOnDefeat: true);
            }
        }

        private static void NormalizeTransformChainZ(Transform leaf, Transform stopAt)
        {
            for (var cur = leaf; cur != null && cur != stopAt; cur = cur.parent)
            {
                var lp = cur.localPosition;
                if (Mathf.Abs(lp.z) > 0.01f)
                    cur.localPosition = new Vector3(lp.x, lp.y, 0f);
            }
        }

        private static void InjectPlayerMoveRange(PlayerAgent player, BoxCollider2D battleRange)
        {
            if (player == null || battleRange == null || PlayerMoveRangeField == null)
                return;

            var list = PlayerMoveRangeField.GetValue(player) as List<BoxCollider2D>;
            if (list == null)
            {
                list = new List<BoxCollider2D>(1);
                PlayerMoveRangeField.SetValue(player, list);
            }

            list.Clear();
            list.Add(battleRange);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (result.Stage != Stage || _battleLayer == null || _finish != null)
                return;

            // 패배는 CombatDefeatCoordinator가 3초 즉시 암전 후 RestorePreBattleState()로 복원합니다.
            if (!result.IsClear)
                return;

            _cleared = true;
            _finish = StartCoroutine(FinishVictoryRoutine());
        }

        private IEnumerator FinishVictoryRoutine()
        {
            // ForthStageSequence.RestoreChat()가 이벤트를 먼저 소비하도록 한 프레임 대기 후 전투 오브젝트를 정리합니다.
            yield return null;
            CleanupBattle(restoreSequenceOnDefeat: false);
            _finish = null;
        }

        public void OnDefeatStarted()
        {
            if (_player != null)
                _player.InputLocked = true;
            if (_boss != null)
                _boss.StopPatterns();
        }

        public void RestorePreBattleState()
        {
            CleanupBattle(restoreSequenceOnDefeat: true);
        }

        private void CleanupBattle(bool restoreSequenceOnDefeat)
        {
            var ready = _activeReady;
            _activeReady = null;

            if (_boss != null)
                _boss.StopPatterns();

            // 까투리톡 ChatSurface(range.parent) 아래에 소환된 분신(CloneUnit), 방화벽(FirewallWall), 투사체 및 감염 분신을 모두 정리합니다.
            ILoveYouCorruptedClone.ClearAll();
            CleanupWeaponSpawns(ready != null && ready.BattleRange != null ? ready.BattleRange.transform.parent : null);

            if (_hudObj != null)
            {
                foreach (var tmp in _hudObj.GetComponentsInChildren<TMP_Text>(true))
                    Tween.StopAll(tmp);
                _hudObj.SetActive(false);
                Destroy(_hudObj);
                _hudObj = null;
            }

            if (_stageCombatObj != null)
            {
                _stageCombatObj.SetActive(false);
                Destroy(_stageCombatObj);
                _stageCombatObj = null;
            }

            if (_battleLayer != null)
            {
                foreach (var tmp in _battleLayer.GetComponentsInChildren<TMP_Text>(true))
                    Tween.StopAll(tmp);
                _battleLayer.gameObject.SetActive(false);
                Destroy(_battleLayer.gameObject);
                _battleLayer = null;
            }

            if (_poolRoot != null)
            {
                foreach (var tmp in _poolRoot.GetComponentsInChildren<TMP_Text>(true))
                    Tween.StopAll(tmp);
                _poolRoot.SetActive(false);
                Destroy(_poolRoot);
                _poolRoot = null;
            }

            // 전투 종료 후 화면 모서리(STAGE_ORIGIN) 등에 남는 파티클 잔상을 즉시 완전 소거합니다.
            ILoveYouFxPlayer.ClearAllActiveEffects();
            ReleaseSpawnedFxSystems();

            _boss = null;
            _player = null;
            if (_activeInstance == this)
                _activeInstance = null;

            if (desktopCanvas != null)
                desktopCanvas.renderMode = _previousRenderMode;

            if (restoreSequenceOnDefeat && ready != null && ready.Sequence != null)
                ready.Sequence.RestoreFromDefeat();

            Cursor.visible = restoreSequenceOnDefeat ? true : _previousCursorVisibility;
        }

        private void EnsureFxSystems()
        {
            if (UIEffectCamera.Instance == null)
            {
                _spawnedFxCameraObj = new GameObject("UIEffectCamera_ILOVEYOU");
                _spawnedFxCameraObj.SetActive(false);
                var fxCam = _spawnedFxCameraObj.AddComponent<UIEffectCamera>();
                FxCamSortingOrderField?.SetValue(fxCam, 5);
                var shader = fxOverlayShader != null ? fxOverlayShader : Shader.Find("SUNFISHH/EffectOverlay");
                if (shader != null)
                    FxCamOverlayShaderField?.SetValue(fxCam, shader);
                _spawnedFxCameraObj.SetActive(true);
            }

            if (EffectPoolManager.Instance == null)
            {
                _spawnedEffectPoolObj = new GameObject("EffectPoolManager_ILOVEYOU");
                _spawnedEffectPoolObj.SetActive(false);
                var pool = _spawnedEffectPoolObj.AddComponent<EffectPoolManager>();
                FxPoolPrewarmField?.SetValue(pool, prewarmEffects ?? Array.Empty<EffectPlayer>());
                _spawnedEffectPoolObj.SetActive(true);
            }
        }

        private void ReleaseSpawnedFxSystems()
        {
            if (_spawnedEffectPoolObj != null)
            {
                _spawnedEffectPoolObj.SetActive(false);
                Destroy(_spawnedEffectPoolObj);
                _spawnedEffectPoolObj = null;
            }

            if (_spawnedFxCameraObj != null)
            {
                _spawnedFxCameraObj.SetActive(false);
                Destroy(_spawnedFxCameraObj);
                _spawnedFxCameraObj = null;
            }
        }

        private static void CleanupWeaponSpawns(Transform chatSurface)
        {
            for (int i = Projectile.Actives.Count - 1; i >= 0; i--)
            {
                var p = Projectile.Actives[i];
                if (p == null) continue;
                p.Despawn();
            }

            for (int i = CloneUnit.Actives.Count - 1; i >= 0; i--)
            {
                var c = CloneUnit.Actives[i];
                if (c == null) continue;
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }

            if (chatSurface == null)
                return;

            foreach (var wall in chatSurface.GetComponentsInChildren<FirewallWall>(true))
            {
                if (wall == null) continue;
                wall.gameObject.SetActive(false);
                Destroy(wall.gameObject);
            }

            foreach (var clone in chatSurface.GetComponentsInChildren<CloneUnit>(true))
            {
                if (clone == null) continue;
                clone.gameObject.SetActive(false);
                Destroy(clone.gameObject);
            }

            foreach (var proj in chatSurface.GetComponentsInChildren<Projectile>(true))
            {
                if (proj == null) continue;
                proj.gameObject.SetActive(false);
                Destroy(proj.gameObject);
            }
        }
    }
}
