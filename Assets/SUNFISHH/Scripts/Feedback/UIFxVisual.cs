using SUNFISHH.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class UIFxVisual : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private Image image; 
        [SerializeField] private float scale = 1f;
        [SerializeField] private float clearDistance = 150f; 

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
                _sprite = _inst.GetComponentInChildren<SpriteRenderer>(true);
                // FX 레이어는 어두운 픽셀이 빠지므로 스프라이트는 UI 이미지로만 그림
                if (_sprite != null) _sprite.enabled = false;
            }
            _inst.SetActive(true);
            Follow(true);
        }

        private void LateUpdate()
        {
            if (_inst == null) return;
            Follow(false);
            if (image != null && _sprite != null && _sprite.sprite != null) image.sprite = _sprite.sprite;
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
            Vector2 pos = transform.position;
            clear |= (pos - _lastPos).sqrMagnitude > clearDistance * clearDistance;
            _lastPos = pos;

            float dir = _flip != null && _flip.lossyScale.x < 0f ? -1f : 1f;
            _inst.transform.localScale = new Vector3(scale * dir, scale, 1f);
            _inst.transform.position = UIEffectCamera.ToFx(pos);
            if (!clear) return;
            foreach (var trail in _trails) trail.Clear();
        }
    }
}
