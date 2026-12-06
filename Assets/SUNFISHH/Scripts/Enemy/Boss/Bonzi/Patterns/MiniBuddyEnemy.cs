using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class MiniBuddyEnemy : AbstractEnemy
    {
        [SerializeField] private float contactRange = 36f;

        public override bool PerformAttack() => TryAttackTarget(contactRange);
    }
}
