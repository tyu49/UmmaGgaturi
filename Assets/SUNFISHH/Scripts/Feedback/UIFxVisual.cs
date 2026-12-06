using SUNFISHH.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class UIFxVisual : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private Image image;
        [SerializeField] private float clearDistance = 150f;
        [SerializeField] private float trailTime = 1.5f;

        private GameObject _inst;
        private SpriteRenderer _sprite;
        private TrailRenderer[] _trails;
        private Transform _flip;
        private Sprite _origin;
        private Vector2 _lastPos;

        private void Awake()
        {
            var render = GetComponentInChildren<AgentRenderer>(true);
            if (render != null)
            {
                _flip = render.transform;
                if (image == null) image = render.GetComponent<Image>();
            }
            if (image != null) _origin = image.sprite;
        }

        private void OnEnable()
        {
            if (_inst == null)
            {
                if (prefab == null || UIEffectCamera.Instance == null) return;
                _inst = Instantiate(prefab, UIEffectCamera.Instance.StageRoot);
                _trails = _inst.GetComponentsInChildren<TrailRenderer>(true);
                if (trailTime > 0f) foreach (var trail in _trails) trail.time = trailTime;
                _sprite = _inst.GetComponentInChildren<SpriteRenderer>(true);
            }
            _inst.SetActive(true);
            Follow(true);
        }

        private void LateUpdate()
        {
            if (_inst != null) Follow(false);
        }

        private void OnDisable()
        {
            if (_inst != null) _inst.SetActive(false);
            if (image != null) image.sprite = _origin;
        }

        private void OnDestroy()
        {
            if (_inst != null) Destroy(_inst);
        }

        private void Follow(bool clear)
        {
            Sprite frame = _sprite != null ? _sprite.sprite : null;
            if (image != null && frame != null) image.sprite = frame;

            var rt = image != null ? image.rectTransform : (RectTransform)transform;
            Vector2 pos = rt.TransformPoint(rt.rect.center);
            clear |= (pos - _lastPos).sqrMagnitude > clearDistance * clearDistance;
            _lastPos = pos;

            float dir = _flip != null && _flip.lossyScale.x < 0f ? -1f : 1f;
            float scale = 1f;
            if (frame != null)
            {
                Vector2 size = frame.rect.size;
                float fit = Mathf.Min(rt.rect.width / size.x, rt.rect.height / size.y);
                float drawn = size.x * fit * Mathf.Abs(rt.lossyScale.x);
                scale = drawn / (frame.bounds.size.x * UIEffectCamera.PixelsPerUnit);
            }
            _inst.transform.localScale = new Vector3(scale * dir, scale, 1f);
            _inst.transform.position = UIEffectCamera.ToFx(pos);
            if (_sprite != null) _inst.transform.position += UIEffectCamera.ToFx(pos) - _sprite.bounds.center;

            if (!clear) return;
            foreach (var trail in _trails) trail.Clear();
        }
    }
}
