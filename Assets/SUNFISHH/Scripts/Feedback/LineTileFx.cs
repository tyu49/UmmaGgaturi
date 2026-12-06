using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    [RequireComponent(typeof(RectTransform))]
    public class LineTileFx : MonoBehaviour
    {
        [SerializeField] private EffectPlayer tilePrefab;
        [SerializeField] private float tileLength = 100f; 
        [SerializeField] private float baseUnits = 1f;
        [SerializeField] private float widthScale = 1f;
        [SerializeField] private bool hideGraphic = true;

        private readonly List<EffectPlayer> _tiles = new();
        private RectTransform _rt;
        private Graphic _graphic;
        private Vector3 _lastPos;
        private Quaternion _lastRot;
        private Vector2 _lastSize;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _graphic = GetComponent<Graphic>();
        }

        private void OnEnable()
        {
            _lastSize = Vector2.zero;
            if (hideGraphic && _graphic != null && tilePrefab != null && UIEffectCamera.CanPlay) _graphic.enabled = false;
        }

        private void LateUpdate()
        {
            if (tilePrefab == null || !UIEffectCamera.CanPlay) return;
            if (_rt.position == _lastPos && _rt.rotation == _lastRot && _rt.rect.size == _lastSize) return;

            _lastPos = _rt.position;
            _lastRot = _rt.rotation;
            _lastSize = _rt.rect.size;
            Rebuild();
        }

        private void Rebuild()
        {
            ReleaseAll();

            Rect r = _rt.rect;
            float length = r.width * Mathf.Abs(_rt.lossyScale.x);
            if (length < 1f) return;

            Vector2 start = _rt.TransformPoint(new Vector3(r.xMin, r.center.y));
            Vector2 dir = _rt.right;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / tileLength));
            float seg = length / count;
            float angle = _rt.eulerAngles.z;

            for (int i = 0; i < count; ++i)
            {
                var fx = UIEffectCamera.Play(tilePrefab, start + dir * (seg * (i + 0.5f)), angle, 1f, null, default, 0f, this);
                if (fx == null) continue;
                fx.transform.localScale = new Vector3(seg / (baseUnits * UIEffectCamera.PixelsPerUnit), widthScale, 1f);
                _tiles.Add(fx);
            }
        }

        private void ReleaseAll()
        {
            foreach (var fx in _tiles) FxTracker.Release(fx, this);
            _tiles.Clear();
        }

        private void OnDisable()
        {
            ReleaseAll();
            if (hideGraphic && _graphic != null) _graphic.enabled = true;
        }
    }
}
