using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 전투 중 창 최대화 등으로 상단 HUD(안정성·경험치·위험도·보스 HP)가 창 버튼과 겹칠 때,
    /// 플레이어나 마우스 커서가 해당 HUD 영역에 접근하면 투명도를 0.2로 낮추고 클릭을 통과시킵니다.
    /// </summary>
    public sealed class BattleHudProximityFader : MonoBehaviour
    {
        [SerializeField, Range(0.05f, 1f)] private float fadedAlpha = 0.2f;
        [SerializeField, Min(0f)] private float detectionPadding = 28f;
        [SerializeField, Min(1f)] private float fadeSpeed = 14f;

        private sealed class HudEntry
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float CurrentAlpha = 1f;
            public bool BaseBlocksRaycasts;
        }

        private readonly List<HudEntry> _entries = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private PlayerAgent _player;
        private Canvas _rootCanvas;

        private void Awake()
        {
            CollectTargets();
        }

        private void OnEnable()
        {
            if (_entries.Count == 0)
                CollectTargets();
            _rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        }

        private void OnDisable()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Group == null) continue;
                entry.CurrentAlpha = 1f;
                entry.Group.blocksRaycasts = entry.BaseBlocksRaycasts;
            }
        }

        private void CollectTargets()
        {
            _entries.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i) as RectTransform;
                if (child == null)
                    continue;

                // 업그레이드 선택 UI는 투명화 대상에서 제외합니다.
                if (child.GetComponent<UpgradeSelectUI>() != null || child.name == "UpgradeSelect")
                    continue;

                var group = child.GetComponent<CanvasGroup>();
                if (group == null)
                    group = child.gameObject.AddComponent<CanvasGroup>();

                _entries.Add(new HudEntry
                {
                    Rect = child,
                    Group = group,
                    CurrentAlpha = 1f,
                    BaseBlocksRaycasts = group.blocksRaycasts
                });
            }
        }

        private void LateUpdate()
        {
            if (_entries.Count == 0)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerAgent>();

            bool hasMouse = Mouse.current != null;
            Vector2 mouseScreen = hasMouse ? Mouse.current.position.ReadValue() : Vector2.zero;

            bool hasPlayer = _player != null && _player.gameObject.activeInHierarchy;
            Vector2 playerScreen = hasPlayer ? WorldToScreen(_player.transform.position) : Vector2.zero;

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Rect == null || entry.Group == null || !entry.Rect.gameObject.activeInHierarchy)
                    continue;

                // BossHpBar 등 외부 스크립트가 alpha=0으로 숨긴 상태는 그대로 유지합니다.
                if (entry.Group.alpha <= 0.001f)
                {
                    entry.CurrentAlpha = 1f;
                    continue;
                }

                Rect screenRect = GetScreenRect(entry.Rect);
                screenRect.min -= Vector2.one * detectionPadding;
                screenRect.max += Vector2.one * detectionPadding;

                bool isNear = (hasMouse && screenRect.Contains(mouseScreen))
                    || (hasPlayer && screenRect.Contains(playerScreen));

                float targetAlpha = isNear ? fadedAlpha : 1f;
                entry.CurrentAlpha = Mathf.MoveTowards(entry.CurrentAlpha, targetAlpha, fadeSpeed * dt);
                entry.Group.alpha = entry.CurrentAlpha;
                // 투명화된 상태에서는 뒤쪽 창의 최소화/최대화/닫기 버튼 클릭을 가로막지 않도록 통과시킵니다.
                entry.Group.blocksRaycasts = isNear ? false : entry.BaseBlocksRaycasts;
            }
        }

        private Vector2 WorldToScreen(Vector3 worldPos)
        {
            var cam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera
                : null;
            return RectTransformUtility.WorldToScreenPoint(cam, worldPos);
        }

        private Rect GetScreenRect(RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = WorldToScreen(_corners[i]);
                if (sp.x < min.x) min.x = sp.x;
                if (sp.y < min.y) min.y = sp.y;
                if (sp.x > max.x) max.x = sp.x;
                if (sp.y > max.y) max.y = sp.y;
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
