using System.Collections;
using UnityEngine;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public abstract class AbstractWeapon : MonoBehaviour
    {
        [SerializeField] protected float _bonusAttackPower;
        [SerializeField] protected LayerMask _whatIsEnemy = 1 << 12;
        [SerializeField] protected float _attackRange = 70f;
        [SerializeField] protected float _attackCool = 0.3f;
        private float _availableAttackTime;

        public void TryAttack(int attackPower)
        {
            if (Time.time < _availableAttackTime) return;
            _availableAttackTime = Time.time + _attackCool;

            StartCoroutine(AttackRoutine());

            var enemies = Physics2D.OverlapCircleAll(transform.position, _attackRange, _whatIsEnemy);
            if (enemies.Length > 0)
                AttackEnemy(enemies, attackPower);
        }

        protected abstract void AttackEnemy(Collider2D[] enemies, int attackPower);

        protected virtual IEnumerator AttackRoutine()
        {
            yield break;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.orangeRed;
            Gizmos.DrawWireSphere(transform.position, _attackRange);
        }
    }
}
