using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class FollowFx : MonoBehaviour
    {
        [SerializeField] private EffectPlayer prefab;
        [SerializeField] private float scale = 1f;
        [SerializeField] private Vector2 offset;
        [SerializeField] private bool alignToMove;
        [SerializeField] private bool hideGraphic = true;

        [Header("End")]
        [SerializeField] private EffectPlayer endPrefab;
        [SerializeField] private float endScale = 1f;

        private Graphic _graphic;
        private EffectPlayer _fx;
        private Vector2 _prevPos;
        private bool _shown;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
        }

        private void OnEnable()
        {
            _shown = false;
            if (hideGraphic && _graphic != null && prefab != null && UIEffectCamera.CanPlay) _graphic.enabled = false;
        }
        
        private void LateUpdate()
        {
            Vector2 pos = transform.position;
            if (!_shown)
            {
                _shown = true;
                _prevPos = pos;
                if (prefab != null && UIEffectCamera.CanPlay)
                    _fx = UIEffectCamera.Play(prefab, pos, 0f, scale, transform, offset, 0f, this);
                return;
            }

            if (alignToMove && FxTracker.IsOwnedBy(_fx, this))
            {
                Vector2 delta = pos - _prevPos;
                if (delta.sqrMagnitude > 0.01f)
                    _fx.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            _prevPos = pos;
        }

        private void OnDisable()
        {
            FxTracker.Release(_fx, this);
            _fx = null;

            if (_shown && endPrefab != null && gameObject.scene.isLoaded && UIEffectCamera.CanPlay)
                UIEffectCamera.Play(endPrefab, transform.position, 0f, endScale);
            _shown = false;

            if (hideGraphic && _graphic != null) _graphic.enabled = true;
        }
    }
}
