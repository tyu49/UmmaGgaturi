using SUNFISHH.Scripts.Status;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    // 잠금 오류: 주변 몬스터에게 보호막
    public class LockErrorEnemy : AbstractSupportEnemy
    {
        [Header("Shield")]
        [SerializeField] private float shieldAmount = 15f;
        [SerializeField] private float shieldMax = 30f;
        [SerializeField] private float shieldDuration = 6f;

        protected override void Support(AbstractEnemy ally)
        {
            ally.Status.Apply(StatusType.Shield, shieldDuration, shieldAmount, shieldMax);
        }
    }
}
