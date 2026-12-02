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

        public override VaccineType Type => VaccineType.Scanner;

        private void OnEnable()
        {
            _attackVisual.enabled = false;
        }

        protected override void AttackEnemy(Collider2D[] enemies, int attackPower)
        {
            foreach (var item in enemies)
            {
                if (item.TryGetComponent(out AbstractEnemy enemy))
                    DealDamage(enemy, attackPower * _bonusAttackPower, transform.position, Type);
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
