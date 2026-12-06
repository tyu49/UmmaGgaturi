using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    [CreateAssetMenu(fileName = "MemzPatternSettings", menuName = "SUNFISHH/Boss/MemzPatternSettings")]
    public class MemezPatternSettingsSO : ScriptableObject
    {
        [field: Header("Common")]
        [field: SerializeField] public float MaxDanger { get; private set; } = 100f;
        [field: SerializeField] public float[] PhaseHpRates { get; private set; } = { 0.75f, 0.5f, 0.25f }; // 이하가 되면 다음 페이즈

        [field: Header("Danger Scale (위험도 100 기준)")]
        [field: SerializeField] public float MaxHpRate { get; private set; } = 1.5f;
        [field: SerializeField] public float MaxDamageRate { get; private set; } = 1.5f;
        [field: SerializeField] public float MinCooldownRate { get; private set; } = 0.7f;

        [field: Header("Teleport")]
        [field: SerializeField] public float TeleportInterval { get; private set; } = 10f;
        [field: SerializeField] public string TeleportNoticeFormat { get; private set; } = "MEMZ가 [{0}](으)로 이동했습니다!";
        [field: SerializeField] public string TeleportNoticeSub { get; private set; } = "WASD로 이동하세요!";
        [field: SerializeField] public string TeleportLabelFormat { get; private set; } = "{0}초 후 이동";
        [field: SerializeField] public float TeleportShakeTime { get; private set; } = 0.3f;
        [field: SerializeField] public float TeleportShakeStrength { get; private set; } = 8f;

        [field: Header("1. Error Window")]
        [field: SerializeField] public float ErrorCooldown { get; private set; } = 4f;
        [field: SerializeField] public Vector2Int ErrorCount { get; private set; } = new(1, 1);
        [field: SerializeField] public float ErrorHighDanger { get; private set; } = 50f;
        [field: SerializeField] public Vector2Int ErrorHighCount { get; private set; } = new(1, 2);
        [field: SerializeField] public int ErrorMaxActive { get; private set; } = 6;
        [field: SerializeField] public float ErrorDangerInterval { get; private set; } = 5f;
        [field: SerializeField] public float ErrorDangerAmount { get; private set; } = 3f;
        [field: SerializeField] public int ErrorDangerMaxTimes { get; private set; } = 3;
        [field: SerializeField] public string ErrorTitle { get; private set; } = "시스템 오류";
        [field: SerializeField] public string ErrorMessage { get; private set; } = "알 수 없는 오류가 발생했습니다.";

        [field: Header("2. Nyan Cat")]
        [field: SerializeField] public float CatCooldown { get; private set; } = 12f;
        [field: SerializeField] public float CatSpeed { get; private set; } = 600f;
        [field: SerializeField] public int CatDamage { get; private set; } = 15;
        [field: SerializeField] public float CatWarnTime { get; private set; } = 0.6f;
        [field: SerializeField] public float CatHitRadius { get; private set; } = 45f;
        [field: SerializeField] public float CatScale { get; private set; } = 1f;
        [field: SerializeField] public float CatScreenMargin { get; private set; } = 150f; // 화면 밖 시작·끝 거리

        [field: Header("3. Infection Zone")]
        [field: SerializeField] public float ZoneCooldown { get; private set; } = 6f;
        [field: SerializeField] public float ZoneRadius { get; private set; } = 70f;
        [field: SerializeField] public float ZoneWarnTime { get; private set; } = 1f;
        [field: SerializeField] public float ZoneDuration { get; private set; } = 6f;
        [field: SerializeField] public float ZoneTickInterval { get; private set; } = 0.5f;
        [field: SerializeField] public int ZoneDamage { get; private set; } = 3;
        [field: SerializeField] public float ZoneNeglectTime { get; private set; } = 15f;
        [field: SerializeField] public float ZoneNeglectDanger { get; private set; } = 4f;
        [field: SerializeField] public float ZoneFadeTime { get; private set; } = 0.6f;
        [field: SerializeField] public float ZoneFxScale { get; private set; } = 1f;

        [field: Header("4. Screen Glitch")]
        [field: SerializeField] public float GlitchCooldown { get; private set; } = 8f;
        [field: SerializeField] public float GlitchInvertTime { get; private set; } = 2f;
        [field: SerializeField] public int GlitchCount { get; private set; } = 1;
        [field: SerializeField] public float GlitchShakeStrength { get; private set; } = 8f;

        [field: Header("5. Summon (보스 창)")]
        [field: SerializeField] public float SummonCooldown { get; private set; } = 2.5f;
        [field: SerializeField] public float[] SummonDangerSteps { get; private set; } = { 0f, 30f, 60f, 90f };
        [field: SerializeField] public int[] SummonMaxAlive { get; private set; } = { 3, 4, 5, 6 }; // 보스 창 몬스터가 이보다 적을 때만
        [field: SerializeField] public float SummonMinDistance { get; private set; } = 60f;

        [field: Header("6. Window Drift")]
        [field: SerializeField] public float DriftSpeed { get; private set; } = 22f;

        public int SummonMaxAliveOf(float danger)
        {
            int count = 0;
            for (int i = 0; i < SummonDangerSteps.Length && i < SummonMaxAlive.Length; ++i)
                if (danger >= SummonDangerSteps[i]) count = SummonMaxAlive[i];
            return count;
        }
        
        public int PhaseOf(float hpRate)
        {
            int phase = 1;
            foreach (float rate in PhaseHpRates)
                if (hpRate <= rate) phase++;
            return phase;
        }
    }
}
