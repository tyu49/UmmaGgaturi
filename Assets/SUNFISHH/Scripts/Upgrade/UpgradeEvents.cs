using SUNFISHH.Scripts.Enemy;

namespace SUNFISHH.Scripts.Upgrade
{
    public readonly struct EnemyKilledEvent
    {
        public readonly AbstractEnemy Enemy;
        public EnemyKilledEvent(AbstractEnemy enemy) => Enemy = enemy;
    }

    public readonly struct XpChangedEvent
    {
        public readonly int Cur;
        public readonly int Need;
        public readonly int Level;

        public XpChangedEvent(int cur, int need, int level)
        {
            Cur = cur;
            Need = need;
            Level = level;
        }
    }

    public readonly struct LevelUpEvent
    {
        public readonly int Level;
        public LevelUpEvent(int level) => Level = level;
    }

    public readonly struct UpgradeAppliedEvent
    {
        public readonly UpgradeDataSO Data;
        public readonly int Rank;
        public readonly string ValueText;

        public UpgradeAppliedEvent(UpgradeDataSO data, int rank, string valueText)
        {
            Data = data;
            Rank = rank;
            ValueText = valueText;
        }
    }

    public readonly struct SignatureAnalyzedEvent
    {
        public readonly EnemyDataSO Data;
        public readonly int Tier;
        public readonly string Message;

        public SignatureAnalyzedEvent(EnemyDataSO data, int tier, string message)
        {
            Data = data;
            Tier = tier;
            Message = message;
        }
    }
}
