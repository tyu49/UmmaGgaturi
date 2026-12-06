using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class UIEffectCamera : MonoBehaviour
    {
        public static readonly Vector3 STAGE_ORIGIN = new(20000f, 20000f, 0f);

        [SerializeField] private float pixelsPerUnit = 100f;
        [SerializeField] private int sortingOrder = 5;
        [SerializeField] private Shader overlayShader;

        private static UIEffectCamera _instance;

        private Camera _camera;
        private RenderTexture _texture;
        private RawImage _image;
        private Material _material;
        private Vector2Int _size;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _instance = null;

        public static UIEffectCamera Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<UIEffectCamera>();
                return _instance;
            }
        }

        public static float PixelsPerUnit => Instance != null ? Instance.pixelsPerUnit : 100f;
        public static bool CanPlay => _instance != null && EffectPoolManager.Instance != null;
        public Transform StageRoot => transform;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_texture != null) _texture.Release();
            if (_texture != null) Destroy(_texture);
            if (_material != null) Destroy(_material);
        }

        private void Build()
        {
            _camera = new GameObject("FxCamera").AddComponent<Camera>();
            _camera.transform.SetParent(transform, false);
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.nearClipPlane = 0.01f;
            _camera.farClipPlane = 100f;
            var urp = _camera.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = false;
            urp.renderShadows = false;

            var canvasObj = new GameObject("FxCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObj.layer = 5;
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var imageObj = new GameObject("FxImage", typeof(RectTransform), typeof(RawImage));
            imageObj.layer = 5;
            imageObj.transform.SetParent(canvasObj.transform, false);
            var rt = (RectTransform)imageObj.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            _image = imageObj.GetComponent<RawImage>();
            _image.raycastTarget = false;
            if (overlayShader == null) overlayShader = Shader.Find("SUNFISHH/EffectOverlay");
            if (overlayShader != null)
            {
                _material = new Material(overlayShader);
                _image.material = _material;
            }

            Resize();
        }

        private void LateUpdate()
        {
            if (Screen.width != _size.x || Screen.height != _size.y) Resize();
        }

        private void Resize()
        {
            _size = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

            if (_texture != null)
            {
                _camera.targetTexture = null;
                _texture.Release();
                Destroy(_texture);
            }

            _texture = new RenderTexture(_size.x, _size.y, 16, RenderTextureFormat.ARGB32) { name = "FxTexture" };
            _camera.targetTexture = _texture;
            _image.texture = _texture;

            Vector2 half = (Vector2)_size * 0.5f / pixelsPerUnit;
            _camera.orthographicSize = half.y;
            _camera.transform.position = STAGE_ORIGIN + new Vector3(half.x, half.y, -10f);
        }

        public static Vector3 ToFx(Vector2 uiPos) => STAGE_ORIGIN + (Vector3)(uiPos / PixelsPerUnit);
        public static Vector2 ToUI(Vector3 fxPos) => (Vector2)(fxPos - STAGE_ORIGIN) * PixelsPerUnit;
        public static EffectPlayer Play(EffectPlayer prefab, Vector2 uiPos, float angle = 0f, float scale = 1f,
            Transform follow = null, Vector2 offset = default, float life = 0f, Object owner = null)
        {
            if (prefab == null) return null;
            if (Instance == null || EffectPoolManager.Instance == null)
            {
                Debug.LogWarning("[UIEffectCamera] UIEffectCamera 또는 EffectPoolManager가 씬에 없음");
                return null;
            }

            var fx = EffectPoolManager.Instance.Play(prefab, ToFx(uiPos), Quaternion.Euler(0f, 0f, angle));
            if (fx == null) return null;

            fx.transform.localScale = Vector3.one * scale;
            FxTracker.Bind(fx, follow, offset, life, owner);
            return fx;
        }
    }
}
