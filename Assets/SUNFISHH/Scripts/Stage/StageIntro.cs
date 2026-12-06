using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Stage
{
    // 시작 연출: 전투 창 닫힘 → 계단식으로 촤라락 → 카운트다운(창 펼치기) → Noblox로 감염(덮개는 전투 중 유지)
    public class StageIntro : MonoBehaviour
    {
        [SerializeField] private string skinWindowName = "Noblox"; // 위장에 쓸 창 (StageSettings 표시 이름)
        [SerializeField] private string titleBarName = "Background_TitleBar";
        [SerializeField] private string skinPartPrefix = "Background_";

        [Header("Close")]
        [SerializeField] private float startDelay = 0.4f;
        [SerializeField] private float closeTime = 0.18f;
        [SerializeField] private float closeStagger = 0.05f;

        [Header("Pop")]
        [SerializeField] private Vector2 cascadeStep = new(60f, 60f);
        [SerializeField] private float popTime = 0.18f;
        [SerializeField] private float popStagger = 0.12f;
        [SerializeField] private float popShakeTime = 0.1f;
        [SerializeField] private float popShakeStrength = 6f;

        [Header("Infect")]
        [SerializeField] private float glitchTime = 0.4f;
        [SerializeField] private int glitchFlicker = 6;
        [SerializeField] private float glitchJitter = 8f;

        private readonly List<RectTransform> _windows = new();
        private readonly List<CanvasGroup> _groups = new();
        private readonly List<CanvasGroup> _covers = new();

        public IEnumerator Play(StageContext context, UpgradeNotice notice)
        {
            Collect(context, out RectTransform skin);
            if (_windows.Count == 0) yield break;

            var player = context.Player;
            if (player != null) player.LockWindowMove();

            yield return new WaitForSeconds(startDelay);
            yield return CloseAll();
            yield return PopAll(context);

            if (player != null) player.UnlockWindowMove();
            yield return Countdown(context, notice);
            yield return Infect(skin);
        }

        private void Collect(StageContext context, out RectTransform skin)
        {
            skin = null;
            _windows.Clear();
            _groups.Clear();
            foreach (var window in context.Windows)
            {
                var win = window.Range != null ? window.Range.GetComponentInParent<AbstractWindow>() : null;
                if (win == null) continue;
                var rt = (RectTransform)win.transform;
                if (_windows.Contains(rt)) continue;

                _windows.Add(rt);
                _groups.Add(rt.TryGetComponent(out CanvasGroup group) ? group : rt.gameObject.AddComponent<CanvasGroup>());
                if (window.DisplayName == skinWindowName) skin = rt;
            }
        }

        private IEnumerator CloseAll()
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                var rt = _windows[i];
                var group = _groups[i];
                Tween.Custom(rt, 1f, 0f, closeTime, (r, v) =>
                {
                    r.localScale = Vector3.one * Mathf.Max(0.01f, v);
                    group.alpha = v;
                }, Ease.InBack);
                yield return new WaitForSeconds(closeStagger);
            }
            yield return new WaitForSeconds(closeTime);
        }

        private IEnumerator PopAll(StageContext context)
        {
            var sizes = new Vector2[_windows.Count];
            Vector2 group = Vector2.zero;
            for (int i = 0; i < _windows.Count; i++)
            {
                var rt = _windows[i];
                sizes[i] = rt.rect.size * Mathf.Abs(rt.parent != null ? rt.parent.lossyScale.x : 1f);
                group = Vector2.Max(group, sizes[i] + cascadeStep * i * ScaleOf(rt));
            }
            Vector2 start = new(Screen.width * 0.5f - group.x * 0.5f, Screen.height * 0.5f + group.y * 0.5f);

            for (int i = 0; i < _windows.Count; i++)
            {
                var rt = _windows[i];
                Vector2 topLeft = start + new Vector2(cascadeStep.x, -cascadeStep.y) * i * ScaleOf(rt);
                Vector2 pivotOffset = new(-rt.pivot.x * sizes[i].x, (1f - rt.pivot.y) * sizes[i].y);
                rt.position = topLeft - pivotOffset;
                rt.SetAsLastSibling();

                var g = _groups[i];
                Tween.Custom(rt, 0f, 1f, popTime, (r, v) =>
                {
                    r.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, v);
                    g.alpha = Mathf.Clamp01(v);
                }, Ease.OutBack);
                context.Shake(popShakeTime, popShakeStrength);
                yield return new WaitForSeconds(popStagger);
            }
            yield return new WaitForSeconds(popTime);
        }

        private IEnumerator Countdown(StageContext context, UpgradeNotice notice)
        {
            var settings = context.Settings;
            int count = Mathf.CeilToInt(settings.IntroTime);
            if (notice != null) notice.Show(settings.IntroTitle, string.Format(settings.IntroSubFormat, count), settings.NoticeColor);

            for (int n = count; n > 0; n--)
            {
                if (notice != null) notice.SetSub(string.Format(settings.IntroSubFormat, n));
                yield return new WaitForSeconds(1f);
            }
        }

        private IEnumerator Infect(RectTransform skin)
        {
            if (skin == null) yield break;

            _covers.Clear();
            foreach (var rt in _windows)
                if (rt != skin) _covers.Add(CreateCover(rt, skin));
            if (_covers.Count == 0) yield break;

            var origins = new Vector2[_covers.Count];
            for (int i = 0; i < _covers.Count; i++) origins[i] = ((RectTransform)_covers[i].transform).anchoredPosition;

            float step = glitchTime / Mathf.Max(1, glitchFlicker);
            for (int f = 0; f < glitchFlicker; f++)
            {
                bool on = f % 2 == 0;
                for (int i = 0; i < _covers.Count; i++)
                {
                    _covers[i].alpha = on ? 1f : 0f;
                    ((RectTransform)_covers[i].transform).anchoredPosition = origins[i] + new Vector2(Random.Range(-glitchJitter, glitchJitter), 0f);
                }
                yield return new WaitForSeconds(step);
            }

            for (int i = 0; i < _covers.Count; i++)
            {
                _covers[i].alpha = 1f;
                ((RectTransform)_covers[i].transform).anchoredPosition = origins[i];
            }
        }

        private static float ScaleOf(RectTransform rt) => Mathf.Abs(rt.parent != null ? rt.parent.lossyScale.x : 1f);

        // skin 창의 배경 파츠를 복제해 target 위를 덮음 (입력은 통과)
        private CanvasGroup CreateCover(RectTransform target, RectTransform skin)
        {
            var obj = new GameObject("NobloxCover", typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)obj.transform;
            rt.SetParent(target, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();

            var group = obj.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            if (skin.TryGetComponent(out Image frame))
            {
                var image = obj.AddComponent<Image>();
                image.sprite = frame.sprite;
                image.type = frame.type;
                image.color = frame.color;
                image.material = frame.material;
                image.raycastTarget = false;
            }

            foreach (Transform part in skin)
            {
                if (!part.name.StartsWith(skinPartPrefix)) continue;
                var clone = (RectTransform)Instantiate(part.gameObject, rt, false).transform;
                if (part.name == titleBarName) FitTitleBar(clone, (RectTransform)part, skin);
            }
            return group;
        }

        // 제목줄을 위쪽 가로 스트레치로, 아이콘·버튼은 가까운 쪽 끝에 붙임 (skin 실제 배치 기준)
        private static void FitTitleBar(RectTransform bar, RectTransform source, RectTransform skin)
        {
            Rect k = skin.rect;
            Rect s = LocalRect(skin, source);
            float left = s.xMin - k.xMin, right = k.xMax - s.xMax, top = k.yMax - s.yMax;

            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(-(left + right), s.height);
            bar.anchoredPosition = new Vector2((left - right) * 0.5f, -top);

            for (int i = 0; i < bar.childCount && i < source.childCount; i++)
            {
                var child = (RectTransform)bar.GetChild(i);
                var src = (RectTransform)source.GetChild(i);
                Rect c = LocalRect(skin, src);
                Vector2 pivot = c.min + Vector2.Scale(c.size, src.pivot);
                float fromLeft = pivot.x - s.xMin, fromRight = s.xMax - pivot.x;
                float edge = fromLeft <= fromRight ? 0f : 1f;

                child.anchorMin = child.anchorMax = new Vector2(edge, 0.5f);
                child.sizeDelta = c.size;
                child.anchoredPosition = new Vector2(edge == 0f ? fromLeft : -fromRight, pivot.y - s.center.y);
            }
        }

        private static readonly Vector3[] Corners = new Vector3[4];

        private static Rect LocalRect(RectTransform space, RectTransform target)
        {
            target.GetWorldCorners(Corners);
            Vector2 min = space.InverseTransformPoint(Corners[0]);
            Vector2 max = space.InverseTransformPoint(Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
