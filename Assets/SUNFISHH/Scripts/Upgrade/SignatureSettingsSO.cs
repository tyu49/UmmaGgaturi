using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    [CreateAssetMenu(fileName = "SignatureSettings", menuName = "SUNFISHH/Upgrade/SignatureSettings", order = 2)]
    public class SignatureSettingsSO : ScriptableObject
    {
        [field: SerializeField, Min(1)] public int KillsPerTier { get; private set; } = 10;
        [field: SerializeField, Min(0)] public int MaxTier { get; private set; } = 5;
        [field: SerializeField] public float DamageBonusPerTier { get; private set; } = 0.05f;
        [field: SerializeField] public float DamageReducePerTier { get; private set; } = 0.05f;
        [field: SerializeField] public string NoticeFormat { get; private set; } = "시그니처 분석: {0} +{1}%!";
    }
}
