using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Status;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class EnemyStateFx : MonoBehaviour
    {
        [Header("Attack: 준비(windup) → 실행")]
        [SerializeField] private float windup;
        [SerializeField] private EffectPlayer windupFx;
        [SerializeField] private float windupScale = 1f;
        [SerializeField] private EffectPlayer actionFx;
        [SerializeField] private float actionScale = 1f;
        [SerializeField] private bool actionFollow = true;
        [SerializeField] private bool actionFaceTarget;

        [Header("공격 적중 (적과 대상 사이)")]
        [SerializeField] private EffectPlayer hitFx;
        [SerializeField] private float hitScale = 1f;

        [Header("공격 상태에서 스스로 죽음 (자폭)")]
        [SerializeField] private EffectPlayer explodeFx;
        [SerializeField] private float explodeScale = 1f;

        [Header("살아있는 동안")]
        [SerializeField] private EffectPlayer aliveFx;
        [SerializeField] private float aliveScale = 1f;

        [Header("상태이상이 있는 동안")]
        [SerializeField] private StatusType statusType = StatusType.Shield;
        [SerializeField] private EffectPlayer statusFx;
        [SerializeField] private float statusScale = 1f;

        private AbstractEnemy _enemy;
        private EffectPlayer _windup;
        private EffectPlayer _action;
        private EffectPlayer _alive;
        private EffectPlayer _status;
        private bool _inAttack;
        private bool _actionPlayed;
        private float _attackStart;

        private void Awake()
        {
            _enemy = GetComponent<AbstractEnemy>();
            if (_enemy == null) enabled = false;
        }

        private void OnEnable()
        {
            if (_enemy == null) return;
            _enemy.Attacked += HandleAttacked;
            _enemy.Died += HandleDied;
        }

        private void OnDisable()
        {
            if (_enemy == null) return;
            _enemy.Attacked -= HandleAttacked;
            _enemy.Died -= HandleDied;
            _inAttack = false;
            Release(ref _windup);
            Release(ref _action);
            Release(ref _alive);
            Release(ref _status);
        }

        private void LateUpdate()
        {
            if (!UIEffectCamera.CanPlay) return;
            if (_enemy.IsDead)
            {
                Release(ref _alive);
                Release(ref _status);
                return;
            }

            if (aliveFx != null && !FxTracker.IsOwnedBy(_alive, this)) _alive = Follow(aliveFx, aliveScale, 0f);
            UpdateStatus();
            UpdateAttack();
        }

        private void UpdateStatus()
        {
            if (statusFx == null) return;
            bool has = _enemy.Status != null && _enemy.Status.Has(statusType);
            bool shown = FxTracker.IsOwnedBy(_status, this);
            if (has && !shown) _status = Follow(statusFx, statusScale, 0f);
            else if (!has && shown) Release(ref _status);
        }

        private void UpdateAttack()
        {
            bool attacking = _enemy.StateMachine != null && _enemy.StateMachine.CurrentType == EnemyStateType.Attack;
            if (attacking && !_inAttack)
            {
                _inAttack = true;
                _actionPlayed = false;
                _attackStart = Time.time;
                if (windupFx != null) _windup = Follow(windupFx, windupScale, windup);
            }
            else if (!attacking && _inAttack)
            {
                _inAttack = false;
                Release(ref _windup);
                if (actionFollow) Release(ref _action);
            }

            if (!_inAttack || _actionPlayed || Time.time - _attackStart < windup) return;

            _actionPlayed = true;
            Release(ref _windup);
            if (actionFx == null) return;

            float angle = actionFaceTarget ? AngleToTarget() : 0f;
            _action = UIEffectCamera.Play(actionFx, transform.position, angle, actionScale,
                actionFollow ? transform : null, default, 0f, this);
        }

        private void HandleAttacked(AbstractEnemy enemy, int damage)
        {
            if (hitFx == null || !UIEffectCamera.CanPlay) return;
            Vector2 pos = transform.position;
            if (_enemy.TargetTrm != null) pos = (pos + (Vector2)_enemy.TargetTrm.position) * 0.5f;
            UIEffectCamera.Play(hitFx, pos, 0f, hitScale);
        }
        
        private void HandleDied(AbstractEnemy enemy)
        {
            if (explodeFx == null || !UIEffectCamera.CanPlay) return;
            if (!_inAttack || _enemy.KilledByPlayer || Time.time - _attackStart < windup - 0.05f) return;
            UIEffectCamera.Play(explodeFx, transform.position, 0f, explodeScale);
        }

        private EffectPlayer Follow(EffectPlayer prefab, float scale, float life)
        {
            return UIEffectCamera.Play(prefab, transform.position, 0f, scale, transform, default, life, this);
        }

        private float AngleToTarget()
        {
            if (_enemy.TargetTrm == null) return 0f;
            Vector2 to = _enemy.TargetTrm.position - transform.position;
            return Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        }

        private void Release(ref EffectPlayer fx)
        {
            FxTracker.Release(fx, this);
            fx = null;
        }
    }
}
