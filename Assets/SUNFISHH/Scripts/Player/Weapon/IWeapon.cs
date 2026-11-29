using System.Collections;
using UnityEngine;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public abstract class AbstractWeapon : MonoBehaviour
    {
        [SerializeField] protected float _bonusAttackPower;

        public abstract void AttackEnemy(Collider2D[] enemies, int attackPower);

        public abstract IEnumerator AttackRoutine();
    }
}