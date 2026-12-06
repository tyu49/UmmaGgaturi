using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    // 가짜 도우미: 작은 보라 고릴라. 기본 추적 + 접촉 피해
    public class MiniBuddyEnemy : AbstractEnemy
    {
        [SerializeField] private float contactRange = 36f;

        public override bool PerformAttack() => TryAttackTarget(contactRange);
    }
}
