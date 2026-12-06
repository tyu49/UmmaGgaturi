using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class EffectSpawnFeedback : AbstractFeedback
    {
        [SerializeField] private EffectPlayer prefab;
        [SerializeField] private Vector2 offset;
        [SerializeField] private bool faceTarget; 
        [SerializeField] private float scale = 1f;
        [SerializeField] private bool follow;
        [SerializeField] private float life; 
        private AbstractEnemy _enemy;
        private EffectPlayer _current;

        private void Awake()
        {
            _enemy = GetComponentInParent<AbstractEnemy>();
        }

        public override void CreateFeedback()
        {
            if (prefab == null) return;

            Vector2 pos = (Vector2)transform.position + offset;
            _current = UIEffectCamera.Play(prefab, pos, faceTarget ? AngleToTarget(pos) : 0f, scale,
                follow ? transform : null, offset, life, this);
        }

        public override void FinishFeedback()
        {
            if (follow) FxTracker.Release(_current, this);
            _current = null;
        }

        private float AngleToTarget(Vector2 from)
        {
            Vector2 dir = Vector2.zero;
            if (_enemy != null && _enemy.TargetTrm != null) dir = (Vector2)_enemy.TargetTrm.position - from;
            else if (_enemy != null) dir = -_enemy.LastHitDir;
            return dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
        }
    }
}
