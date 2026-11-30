using System.Collections;
using UnityEngine;
using NotImplementedException = System.NotImplementedException;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class CloneWeapon : AbstractWeapon
    {
        public override void AttackEnemy(Collider2D[] enemies, int attackPower)
        {
            throw new NotImplementedException();
        }

        public override IEnumerator AttackRoutine()
        {
            throw new NotImplementedException();
        }
    }
}