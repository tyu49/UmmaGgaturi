using PrimeTween;
using SUNFISHH.Scripts.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Feedback
{
    public class DissolveFeedback : AbstractFeedback
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private Material dissolveMaterial;
        [SerializeField] private float duration = 0.8f; 
        [SerializeField] private float edgeWidth = 0.08f;

        private static readonly int DISSOLVE_HASH = Shader.PropertyToID("_DissolveValue");
        private static readonly int EDGE_HASH = Shader.PropertyToID("_EdgeWidth");

        private Material _material;
        private Material _originMaterial;
        private AbstractEnemy _enemy;
        private Tween _tween;

        private void Awake()
        {
            if (targetImage == null) targetImage = BlinkFeedback.FindAgentImage(transform);
            _enemy = GetComponentInParent<AbstractEnemy>();

            _material = new Material(dissolveMaterial);
            _material.SetFloat(EDGE_HASH, edgeWidth);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        public override void CreateFeedback()
        {
            if (_material == null || !isActiveAndEnabled) return;
            FinishFeedback();

            _originMaterial = targetImage.material;
            targetImage.material = _material;

            float time = _enemy != null && _enemy.Data != null ? _enemy.Data.DeadDestroyDelay : duration;
            _tween = Tween.Custom(this, -edgeWidth, 1f, time, (f, v) => f.SetDissolve(v));
        }

        public override void FinishFeedback()
        {
            if (_tween.isAlive) _tween.Stop();
            if (_originMaterial == null) return;

            targetImage.material = _originMaterial;
            _originMaterial = null;
        }

        private void SetDissolve(float value)
        {
            _material.SetFloat(DISSOLVE_HASH, value);
            targetImage.SetMaterialDirty();
        }
    }
}
