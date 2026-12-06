using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 전투 패배·전환 시 화면을 가리고 지정 시간 동안 유지하는 화면 전환 전략 인터페이스입니다.
    /// </summary>
    public interface IScreenTransition
    {
        IEnumerator Execute(float holdSeconds, Action onObscured);
    }

    /// <summary>
    /// 별도 페이드 애니메이션 없이 즉시 검은 화면으로 암전한 뒤, 지정 시간 유지 후 바로 복귀하는 구현체입니다.
    /// </summary>
    public sealed class InstantBlackoutTransition : IScreenTransition
    {
        private readonly int _sortingOrder;

        public InstantBlackoutTransition(int sortingOrder = short.MaxValue - 1)
        {
            _sortingOrder = sortingOrder;
        }

        public IEnumerator Execute(float holdSeconds, Action onObscured)
        {
            GameObject overlay = CreateBlackoutOverlay(_sortingOrder);
            try
            {
                // 암전 프레임이 먼저 렌더되도록 한 프레임 대기한 뒤 뒤쪽 배경화면 복원을 수행합니다.
                yield return null;
                onObscured?.Invoke();

                float duration = Mathf.Max(0f, holdSeconds);
                if (duration > 0f)
                    yield return new WaitForSecondsRealtime(duration);
            }
            finally
            {
                if (overlay != null)
                {
                    overlay.SetActive(false);
                    UnityEngine.Object.Destroy(overlay);
                }
            }
        }

        private static GameObject CreateBlackoutOverlay(int sortingOrder)
        {
            var go = new GameObject("Combat Defeat Blackout", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            if (go.layer < 0)
                go.layer = 5;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = true;

            return go;
        }
    }
}
