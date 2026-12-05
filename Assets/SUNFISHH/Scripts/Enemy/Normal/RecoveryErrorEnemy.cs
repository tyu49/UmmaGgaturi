using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 복구 오류: 주변 다친 몬스터 회복
    public class RecoveryErrorEnemy : AbstractSupportEnemy
    {
        [Header("Heal")]
        [SerializeField, Range(0f, 1f)] private float healRate = 0.1f; // 최대 체력 비율

        protected override bool CanSupport(AbstractEnemy ally) => ally.IsHurt;

        protected override void Support(AbstractEnemy ally)
        {
            ally.Heal(ally.Data.MaxHp * healRate);
        }
    }
}
