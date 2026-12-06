using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    [CreateAssetMenu(fileName = "BonziPatternSettings", menuName = "SUNFISHH/Boss/BonziPatternSettings")]
    public class BonziPatternSettingsSO : ScriptableObject
    {
        [field: Header("Common")]
        [field: SerializeField] public float MaxDanger { get; private set; } = 100f;

        [field: Header("Danger Scale (위험도 100 기준)")]
        [field: SerializeField] public float MaxHpRate { get; private set; } = 1.5f;
        [field: SerializeField] public float MaxDamageRate { get; private set; } = 1.5f;
        [field: SerializeField] public float MinCooldownRate { get; private set; } = 0.7f;

        [field: Header("1. Ad Popup")]
        [field: SerializeField] public float AdCooldown { get; private set; } = 5f;
        [field: SerializeField] public Vector2Int AdCount { get; private set; } = new(1, 1);
        [field: SerializeField] public int AdMaxActive { get; private set; } = 5;
        [field: SerializeField] public float AdDangerInterval { get; private set; } = 5f;
        [field: SerializeField] public float AdDangerAmount { get; private set; } = 3f;
        [field: SerializeField] public int AdDangerMaxTimes { get; private set; }
        [field: SerializeField] public string AdTitle { get; private set; } = "BonziBUDDY";
        [field: SerializeField] public string AdMessage { get; private set; } = "무료 서비스를 이용하시겠습니까?";

        [field: Header("2. Banana")]
        [field: SerializeField] public float BananaCooldown { get; private set; } = 2f;
        [field: SerializeField] public float BananaSpeed { get; private set; } = 350f;
        [field: SerializeField] public int BananaDamage { get; private set; } = 8;
        [field: SerializeField] public float BananaRadius { get; private set; } = 22f;

        [field: Header("2-1. Window Jump")]
        [field: SerializeField] public float JumpIntervalMin { get; private set; } = 5f;
        [field: SerializeField] public float JumpIntervalMax { get; private set; } = 7f;
        [field: SerializeField] public float JumpDuration { get; private set; } = 1.1f;
        [field: SerializeField] public float JumpArcHeight { get; private set; } = 140f;
        [field: SerializeField] public float JumpScaleBoost { get; private set; } = 0.28f;
        [field: SerializeField] public int JumpBananaCount { get; private set; } = 3;

        [field: Header("3. Hey Shockwave")]
        [field: SerializeField] public float HeyCooldown { get; private set; } = 4.5f;
        [field: SerializeField] public string HeyText { get; private set; } = "Hey!!";
        [field: SerializeField] public float HeyGrowTime { get; private set; } = 0.2f;
        [field: SerializeField] public float HeyGrowScale { get; private set; } = 1.4f;
        [field: SerializeField] public float HeyWarnTime { get; private set; } = 0.55f;
        [field: SerializeField] public float HeyFlyDistance { get; private set; } = 120f;
        [field: SerializeField] public float HeyFlyTime { get; private set; } = 0.15f;
        [field: SerializeField] public float HeyRadius { get; private set; } = 110f;
        [field: SerializeField] public float HeyWaveTime { get; private set; } = 0.35f;
        [field: SerializeField] public int HeyDamage { get; private set; } = 12;

        [field: Header("4. Mini Buddy")]
        [field: SerializeField] public float MiniCooldown { get; private set; } = 6f;
        [field: SerializeField] public float[] MiniDangerSteps { get; private set; } = { 0f, 30f, 60f, 90f };
        [field: SerializeField] public int[] MiniMaxAlive { get; private set; } = { 1, 2, 3, 4 };
        [field: SerializeField] public float MiniSpawnOffset { get; private set; } = 80f;

        public int MiniMaxAliveOf(float danger)
        {
            int count = 0;
            for (int i = 0; i < MiniDangerSteps.Length && i < MiniMaxAlive.Length; ++i)
                if (danger >= MiniDangerSteps[i]) count = MiniMaxAlive[i];
            return count;
        }
    }
}
