using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using PrimeTween;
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

        private static ILoveYouGameBattle _activeInstance;

        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private CanvasScaler desktopScaler;
        [SerializeField] private Boss_ILOVEYOU bossPrefab;
        [SerializeField] private PlayerAgent playerTemplate;
        [SerializeField] private GameObject battleHudPrefab;

        private RectTransform _battleLayer;
        private GameObject _hudObj;
        private GameObject _stageCombatObj;
        private GameObject _poolRoot;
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
                // Stage 4에서는 위험도·경험치 바를 숨기고 BossHpBar를 우상단 최상단으로 배치합니다.
                var dangerBar = _hudObj.transform.Find("VirusDangerBar");
                if (dangerBar != null)
                    dangerBar.gameObject.SetActive(false);
                var xpBar = _hudObj.transform.Find("XpBar");
                if (xpBar != null)
                    xpBar.gameObject.SetActive(false);
                var bossHpBar = _hudObj.transform.Find("BossHpBar") as RectTransform;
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

            // 까투리톡 ChatSurface(range.parent) 아래에 소환된 분신(CloneUnit), 방화벽(FirewallWall), 투사체를 모두 정리합니다.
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
