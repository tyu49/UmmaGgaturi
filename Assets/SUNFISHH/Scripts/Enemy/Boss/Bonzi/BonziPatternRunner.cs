using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.System;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class BonziPatternRunner : MonoBehaviour
    {
        [SerializeField] private BonziPatternSettingsSO settings;
        [SerializeField] private VirusEnum dangerSource = VirusEnum.BonziBuddy;
        [SerializeField] private int attackLayerSorting = 20;

        private readonly List<AbstractBonziPattern> _patterns = new();

        private VirusManager _virusManager;
        private VirusDangerController _dangerController;
        private GameObject _attackLayer;
        private bool _running;

        public BonziPatternSettingsSO Settings => settings;
        public BonziBoss Boss { get; private set; }
        public StageContext Context { get; private set; }
        public PlayerAgent Player => Context?.Player;
        public IReadOnlyList<BoxCollider2D> Ranges => Context.Ranges;
        public RectTransform EffectLayer { get; private set; }
        public RectTransform ShotLayer { get; private set; }
        public RectTransform PopupLayer { get; private set; }

        public float Danger => _virusManager != null ? _virusManager.GetDanger(dangerSource) : 0f;
        public float Danger01 => settings == null || settings.MaxDanger <= 0f ? 0f : Mathf.Clamp01(Danger / settings.MaxDanger);
        public float DamageRate => settings == null ? 1f : Mathf.Lerp(1f, settings.MaxDamageRate, Danger01);
        public float CooldownRate => settings == null ? 1f : Mathf.Lerp(1f, settings.MinCooldownRate, Danger01);
        public bool IsRunning => _running;

        private void Awake()
        {
            GetComponentsInChildren(true, _patterns);
        }

        private void OnDestroy()
        {
            StopAll();
            ClearAll();
            if (_attackLayer != null) Destroy(_attackLayer);
        }

        public void Begin(BonziBoss boss, StageContext context)
        {
            if (settings == null)
            {
                Debug.LogWarning($"[{name}] BonziPatternSettingsSO가 비어있음");
                return;
            }

            Boss = boss;
            Context = context;
            _virusManager = FindAnyObjectByType<VirusManager>();
            _dangerController = FindAnyObjectByType<VirusDangerController>();

            CreateAttackLayer();
            foreach (var pattern in _patterns) pattern.Init(this);

            _running = true;
        }

        private void Update()
        {
            if (!_running) return;
            if (Boss == null || Boss.IsDead || (Player != null && Player.IsDead)) return;

            Boss.SetDangerScale(Danger01);

            foreach (var pattern in _patterns)
                if (pattern.isActiveAndEnabled && pattern.CanUse()) pattern.Use();
        }

        public void StopAll()
        {
            _running = false;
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

        #region 위치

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

            _attackLayer = new GameObject("BonziAttackLayer", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _attackLayer.layer = 5;
            _attackLayer.transform.SetParent(root, false);
            Stretch((RectTransform)_attackLayer.transform);
            var layerCanvas = _attackLayer.GetComponent<Canvas>();
            if (root == null) layerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = attackLayerSorting;

            EffectLayer = CreateChild("Effects");
            ShotLayer = CreateChild("Shots");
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
