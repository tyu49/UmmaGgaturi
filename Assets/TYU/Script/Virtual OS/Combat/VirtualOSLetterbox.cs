using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 게임 도중(일반 바탕화면 및 모든 전투 스테이지) Virtaul OS 영역(1440x1080) 바깥의 화면 여백을
    /// 해상도·Canvas RenderMode와 무관하게 항상 순수 검은색으로 유지합니다.
    /// </summary>
    public sealed class VirtualOSLetterbox : MonoBehaviour
    {
        private const int LetterboxSortingOrder = 5000;

        [SerializeField] private Canvas desktopCanvas;
        [SerializeField] private RectTransform virtualOsRect;

        private readonly Vector3[] _corners = new Vector3[4];
        private GameObject _canvasObj;
        private RectTransform _leftBar;
        private RectTransform _rightBar;
        private RectTransform _bottomBar;
        private RectTransform _topBar;

        private void Awake()
        {
            BuildLetterboxCanvas();
        }

        private void OnEnable()
        {
            if (_canvasObj != null)
                _canvasObj.SetActive(true);
            UpdateBars();
        }

        private void OnDisable()
        {
            if (_canvasObj != null)
                _canvasObj.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_canvasObj != null)
            {
                Destroy(_canvasObj);
                _canvasObj = null;
            }
        }

        private void LateUpdate()
        {
            UpdateBars();
        }

        private void BuildLetterboxCanvas()
        {
            if (_canvasObj != null)
                return;

            _canvasObj = new GameObject("VirtualOS Letterbox Canvas", typeof(RectTransform), typeof(Canvas));
            _canvasObj.layer = 5;
            _canvasObj.transform.SetParent(transform, false);

            var canvas = _canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = LetterboxSortingOrder;

            _leftBar = CreateBlackBar(_canvasObj.transform, "LeftMask");
            _rightBar = CreateBlackBar(_canvasObj.transform, "RightMask");
            _bottomBar = CreateBlackBar(_canvasObj.transform, "BottomMask");
            _topBar = CreateBlackBar(_canvasObj.transform, "TopMask");
        }

        private static RectTransform CreateBlackBar(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 5;
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private void UpdateBars()
        {
            if (virtualOsRect == null || _leftBar == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            virtualOsRect.GetWorldCorners(_corners);
            Camera cam = null;
            if (desktopCanvas != null && desktopCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = desktopCanvas.worldCamera != null ? desktopCanvas.worldCamera : Camera.main;

            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, _corners[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, _corners[2]);

            float left = Mathf.Clamp01(bl.x / Screen.width);
            float right = Mathf.Clamp01(tr.x / Screen.width);
            float bottom = Mathf.Clamp01(bl.y / Screen.height);
            float top = Mathf.Clamp01(tr.y / Screen.height);

            ApplyAnchor(_leftBar, new Vector2(0f, 0f), new Vector2(left, 1f));
            ApplyAnchor(_rightBar, new Vector2(right, 0f), new Vector2(1f, 1f));
            ApplyAnchor(_bottomBar, new Vector2(left, 0f), new Vector2(right, bottom));
            ApplyAnchor(_topBar, new Vector2(left, top), new Vector2(right, 1f));
        }

        private static void ApplyAnchor(RectTransform rt, Vector2 min, Vector2 max)
        {
            bool visible = (max.x - min.x) > 0.0001f && (max.y - min.y) > 0.0001f;
            if (rt.gameObject.activeSelf != visible)
                rt.gameObject.SetActive(visible);

            if (!visible)
                return;

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
