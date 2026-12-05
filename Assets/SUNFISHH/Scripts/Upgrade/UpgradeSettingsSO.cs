using System.Collections.Generic;
using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    [CreateAssetMenu(fileName = "UpgradeSettings", menuName = "SUNFISHH/Upgrade/UpgradeSettings", order = 1)]
    public class UpgradeSettingsSO : ScriptableObject
    {
        [field: Header("Choice")]
        [field: SerializeField] public List<UpgradeDataSO> Upgrades { get; private set; } = new();
        [field: SerializeField, Min(1)] public int ChoiceCount { get; private set; } = 3;
        [field: SerializeField] public bool ForceRecoveryWhenEmpty { get; private set; } = true;

        [field: Header("Level")]
        [field: SerializeField] public int[] XpCurve { get; private set; } = { 15, 25, 40 };
        [field: SerializeField] public float XpGrowth { get; private set; } = 1.25f;
        [field: SerializeField] public int LevelUpHeal { get; private set; } = 15;
        [field: SerializeField] public string VersionFormat { get; private set; } = "정의 v1.{0} 설치!";

        [field: Header("Select UI")]
        [field: SerializeField] public float SelectInputLock { get; private set; } = 0.3f;
        [field: SerializeField] public bool PauseOnSelect { get; private set; } = true;
        [field: SerializeField] public float NoticeDuration { get; private set; } = 3.5f;

        [field: Header("Combat End")]
        [field: SerializeField] public int CombatClearHeal { get; private set; } = 25;
        [field: SerializeField] public float CombatClearDangerReduce { get; private set; } = 10f;
        [field: SerializeField] public bool ResetOnRestart { get; private set; } = true;
        [field: SerializeField] public bool KeepBetweenStages { get; private set; } = true;

        // 레벨 n → n+1 필요 경험치
        public int GetNeedXp(int level)
        {
            if (XpCurve == null || XpCurve.Length == 0) return 1;
            if (level < XpCurve.Length) return Mathf.Max(1, XpCurve[level]);

            int last = XpCurve.Length - 1;
            return Mathf.Max(1, Mathf.FloorToInt(XpCurve[last] * Mathf.Pow(XpGrowth, level - last) + 0.5f));
        }
    }
}
