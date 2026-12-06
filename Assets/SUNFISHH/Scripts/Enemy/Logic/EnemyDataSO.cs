using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    [CreateAssetMenu(fileName = "EnemyData", menuName = "SUNFISHH/EnemyData", order = 0)]
    public class EnemyDataSO : ScriptableObject
    {
        [field: Header("Info")]
        [field: SerializeField] public string EnemyName { get; private set; } = "Enemy";
        [field: SerializeField] public string DisplayName { get; private set; } // 시그니처 알림 이름
        [field: SerializeField, Min(0)] public int Xp { get; private set; } = 1;

        [field: Header("Stat")]
        [field: SerializeField, Min(1)] public int MaxHp { get; private set; } = 3;
        [field: SerializeField] public float MoveSpeed { get; private set; } = 150f;
        [field: SerializeField] public float DetectRange { get; private set; } = 400f;
        [field: SerializeField] public float AttackRange { get; private set; } = 60f;
        [field: SerializeField] public float AttackCoolTime { get; private set; } = 1f;
        [field: SerializeField] public int AttackDamage { get; private set; } = 1;

        [field: Header("Weakness")]
        [field: SerializeField] public VaccineType Weakness { get; private set; } // 상성 백신 (2배 피해)

        [field: Header("Attack")]
        public bool UseAnimationEvents { get; private set; }
        public float AttackWindup { get; private set; } = 0.25f;
        public float AttackDuration { get; private set; } = 0.5f;

        [field: Header("Hit / Dead")]
        [field: SerializeField] public float HitStunTime { get; private set; } = 0.2f;
        [field: SerializeField] public float KnockbackDistance { get; private set; } = 20f;
        [field: SerializeField] public float DeadDestroyDelay { get; private set; } = 0.5f;

        [field: Header("Idle Wander")]
        [field: SerializeField] public float WanderWaitMin { get; private set; } = 0.5f;
        [field: SerializeField] public float WanderWaitMax { get; private set; } = 1.5f;

        [field: Header("Proliferate")]
        [field: SerializeField] public bool CanProliferate { get; private set; }
        [field: SerializeField] public float ProliferateTime { get; private set; } = 10f;
        [field: SerializeField, Range(0f, 1f)] public float DeathSplitChance { get; private set; }
        [field: SerializeField, Min(0)] public int MaxCount { get; private set; } // 0 = 제한 없음

        [field: Header("Window Range")]
        [field: SerializeField] public float ArriveDistance { get; private set; } = 2f;
    }
}
