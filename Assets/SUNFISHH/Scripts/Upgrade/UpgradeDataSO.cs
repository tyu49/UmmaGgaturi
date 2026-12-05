using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    [CreateAssetMenu(fileName = "Upgrade", menuName = "SUNFISHH/Upgrade/UpgradeData", order = 0)]
    public class UpgradeDataSO : ScriptableObject
    {
        [field: Header("Info")]
        [field: SerializeField] public UpgradeType Id { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; } = "강화";
        [field: SerializeField, TextArea] public string Description { get; private set; }
        [field: SerializeField] public Sprite Icon { get; private set; }
        [field: SerializeField] public Color Color { get; private set; } = Color.white;

        [field: Header("Rank")]
        [field: SerializeField] public int MaxRank { get; private set; } = 5; // 0 이하 = 무제한
        [field: SerializeField] public float ValuePerRank { get; private set; } = 1f;
        [field: SerializeField] public string CurrentFormat { get; private set; } = "{0}";

        [field: Header("Condition")]
        [field: SerializeField] public UpgradeCondition Condition { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float ConditionValue { get; private set; }

        public bool IsUnlimited => MaxRank <= 0;
        public bool IsMaxed(int rank) => !IsUnlimited && rank >= MaxRank;
    }
}
