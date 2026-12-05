namespace SUNFISHH.Scripts.System
{
    public class CombatEndEvent
    {
        public CombatEndEvent(int stage, bool isClear)
        {
            Stage = stage;
            IsClear = isClear;
        }

        public int Stage { get; private set; }
        public bool IsClear { get; private set; } 
    }
}
