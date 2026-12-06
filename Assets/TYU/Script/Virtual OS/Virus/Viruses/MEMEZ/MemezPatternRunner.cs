using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class MemezPatternRunner : MonoBehaviour
    {
        [SerializeField] private MemezPatternSettingsSO settings;
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private int attackLayerSorting = 20;

        [Header("Teleport")]
        [SerializeField] private TMP_Text teleportLabel;
        [SerializeField] private EffectPlayer teleportFx;
        [SerializeField] private float teleportFxScale = 1.5f;

        private readonly List<AbstractMemezPattern> _patterns = new();

        private VirusManager _virusManager;
        private VirusDangerController _dangerController;
        private GameObject _attackLayer;
        private bool _running;
        private float _teleportTime;
        private int _shownSeconds = -1;

        public MemezPatternSettingsSO Settings => settings;
        public MemezBoss Boss { get; private set; }
        public StageContext Context { get; private set; }
        public PlayerAgent Player => Context?.Player;
        public IReadOnlyList<EnemySpawner> Spawners => Context.Spawners;
        public IReadOnlyList<BoxCollider2D> Ranges => Context.Ranges;
        public RectTransform ZoneLayer { get; private set; }
        public RectTransform PopupLayer { get; private set; }

        public float Danger => _virusManager != null ? _virusManager.GetDanger(dangerSource) : 0f;
        public float Danger01 => settings == null || settings.MaxDanger <= 0f ? 0f : Mathf.Clamp01(Danger / settings.MaxDanger);
        public float DamageRate => settings == null ? 1f : Mathf.Lerp(1f, settings.MaxDamageRate, Danger01);
        public float CooldownRate => settings == null ? 1f : Mathf.Lerp(1f, settings.MinCooldownRate, Danger01);
        public bool IsRunning => _running;

        public int Phase => Boss == null || settings == null ? 1 : settings.PhaseOf(Boss.Hp / Mathf.Max(1f, Boss.Data.MaxHp));

        private void Awake()
        {
            GetComponentsInChildren(true, _patterns);
            if (teleportLabel != null) teleportLabel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            StopAll();
            ClearAll();
            if (_attackLayer != null) Destroy(_attackLayer);
        }

        public void Begin(MemezBoss boss, StageContext context)
        {
            if (settings == null)
            {
                Debug.LogWarning($"[{name}] MemezPatternSettingsSO가 비어있음");
                return;
            }

            Boss = boss;
            Context = context;
            _virusManager = FindAnyObjectByType<VirusManager>();
            _dangerController = FindAnyObjectByType<VirusDangerController>();

            CreateAttackLayer();
            foreach (var pattern in _patterns) pattern.Init(this);

            _running = true;
            _teleportTime = Time.time + settings.TeleportInterval;
            if (teleportLabel != null) teleportLabel.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_running) return;
            if (Boss == null || Boss.IsDead || (Player != null && Player.IsDead)) return;

            Boss.SetDangerScale(Danger01);
            UpdateTeleport();

            foreach (var pattern in _patterns)
                if (pattern.isActiveAndEnabled && pattern.CanUse()) pattern.Use();
        }

        public void StopAll()
        {
            _running = false;
            if (teleportLabel != null) teleportLabel.gameObject.SetActive(false);
            foreach (var pattern in _patterns)
                if (pattern != null) pattern.Stop();
        }

        public void ClearAll()
        {
            foreach (var pattern in _patterns)
                if (pattern != null) pattern.ClearSpawned();
        }

        public void AddDanger(float amount)
        {
            if (_dangerController != null) _dangerController.AddDanger(amount);
            else if (_virusManager != null) _virusManager.AddDanger(dangerSource, amount, settings.MaxDanger);
        }

        #region 이동

        private void UpdateTeleport()
        {
            float remain = _teleportTime - Time.time;
            if (remain <= 0f)
            {
                Teleport();
                _teleportTime = Time.time + settings.TeleportInterval;
                return;
            }

            int seconds = Mathf.CeilToInt(remain);
            if (teleportLabel == null || seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            teleportLabel.SetText(string.Format(settings.TeleportLabelFormat, seconds));
        }

        private void Teleport()
        {
            var target = RandomRange(Boss.Range);
            if (target == null) return;

            PlayFx(Boss.transform.position);
            Boss.MoveToWindow(target);
            PlayFx(Boss.transform.position);

            var window = Context.WindowOf(target);
            Context.Notice(string.Format(settings.TeleportNoticeFormat, window != null ? window.DisplayName : target.transform.parent.name),
                settings.TeleportNoticeSub);
            Context.Shake(settings.TeleportShakeTime, settings.TeleportShakeStrength);
        }

        private void PlayFx(Vector2 pos)
        {
            if (teleportFx != null && UIEffectCamera.CanPlay) UIEffectCamera.Play(teleportFx, pos, 0f, teleportFxScale);
        }

        #endregion

        #region 위치

        public EnemySpawner SpawnerOf(BoxCollider2D range) => Context.WindowOf(range)?.Spawner;
        
        public BoxCollider2D RandomRange(BoxCollider2D exclude = null)
        {
            int count = 0;
            BoxCollider2D picked = null;
            foreach (var range in Ranges)
            {
                if (range == null || range == exclude || !range.gameObject.activeInHierarchy) continue;
                var window = range.GetComponentInParent<AbstractWindow>();
                if (AbstractWindow.IsBlockedBy(window)) continue;
                if (Random.Range(0, ++count) == 0) picked = range;
            }
            return picked;
        }

        public static Vector2 RandomPointIn(BoxCollider2D range, Vector2 padding)
        {
            Rect r = AbstractAgent.GetWorldRect(range);
            float x = r.width > padding.x * 2f ? Random.Range(r.xMin + padding.x, r.xMax - padding.x) : r.center.x;
            float y = r.height > padding.y * 2f ? Random.Range(r.yMin + padding.y, r.yMax - padding.y) : r.center.y;
            return new Vector2(x, y);
        }

        #endregion

        private void CreateAttackLayer()
        {
            if (_attackLayer != null) return;

            Transform root = null;
            if (Player != null)
            {
                var canvas = Player.GetComponentInParent<Canvas>();
                if (canvas != null) root = canvas.rootCanvas.transform;
            }

            _attackLayer = new GameObject("MemzAttackLayer", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _attackLayer.layer = 5;
            _attackLayer.transform.SetParent(root, false);
            Stretch((RectTransform)_attackLayer.transform);
            var layerCanvas = _attackLayer.GetComponent<Canvas>();
            if (root == null) layerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = attackLayerSorting;

            ZoneLayer = CreateChild("Zones");
            PopupLayer = CreateChild("Popups");
        }

        private RectTransform CreateChild(string childName)
        {
            var obj = new GameObject(childName, typeof(RectTransform));
            obj.layer = 5;
            obj.transform.SetParent(_attackLayer.transform, false);
            var rt = (RectTransform)obj.transform;
            Stretch(rt);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
