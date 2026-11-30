using System.Collections;
using SUNFISHH.Scripts.Enemy;
using UnityEngine;
using UnityEngine.UI;
using NotImplementedException = System.NotImplementedException;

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

        public override void AttackEnemy(Collider2D[] enemies, int _attackPower)
        {
            StartCoroutine(AttackRoutine());
            foreach (var item in enemies)
            {
                item.gameObject.GetComponent<AbstractEnemy>().TakeDamage(_attackPower * _bonusAttackPower, transform.position);
            }
        }

        public override IEnumerator AttackRoutine()
        {
            _attackVisual.enabled = true;
            yield return new WaitForSeconds(_attackVisualDur);
            _attackVisual.enabled = false;
        }
    }
}