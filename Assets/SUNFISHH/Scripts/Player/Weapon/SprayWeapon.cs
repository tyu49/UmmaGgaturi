using System.Collections;
using SUNFISHH.Scripts.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class SprayWeapon : AbstractWeapon
    {
        [SerializeField] private Image _attackVisual;
        [SerializeField] private float _attackVisualDur;

        private void OnEnable()
        {
            _attackVisual.enabled = false;
        }

        protected override void AttackEnemy(Collider2D[] enemies, int attackPower)
        {
            foreach (var item in enemies)
            {
                if (item.TryGetComponent(out AbstractEnemy enemy))
                    enemy.TakeDamage(attackPower * _bonusAttackPower, transform.position);
            }
        }

        protected override IEnumerator AttackRoutine()
        {
            _attackVisual.enabled = true;
            yield return new WaitForSeconds(_attackVisualDur);
            _attackVisual.enabled = false;
        }
    }
}
