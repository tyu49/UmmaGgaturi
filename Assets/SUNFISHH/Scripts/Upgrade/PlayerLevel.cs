using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using TYU.Script;
using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    public class PlayerLevel : MonoBehaviour
    {
        [SerializeField] private UpgradeSettingsSO settings;
        [SerializeField] private DamageTextFeedback levelText;
        [SerializeField] private Color levelTextColor = new(0f, 0.94f, 1f, 1f);

        private PlayerAgent _player;

        public int CurXp { get; private set; }
        public int Level { get; private set; }
        public int PendingLevelUps { get; private set; }
        public int NeedXp => settings != null ? settings.GetNeedXp(Level) : 1;
        public UpgradeSettingsSO Settings => settings;

        private void Awake()
        {
            _player = GetComponent<PlayerAgent>();
            if (levelText == null) levelText = GetComponentInChildren<DamageTextFeedback>(true);
        }

        private void OnEnable() => EventBus<EnemyKilledEvent>.Subscribe(HandleEnemyKilled);
        private void OnDisable() => EventBus<EnemyKilledEvent>.Unsubscribe(HandleEnemyKilled);

        private void Start() => PublishXp();

        private void HandleEnemyKilled(EnemyKilledEvent e)
        {
            if (e.Enemy != null && e.Enemy.Data != null) AddXp(e.Enemy.Data.Xp);
        }

        public void AddXp(int amount)
        {
            if (amount <= 0 || settings == null) return;

            CurXp += amount;
            while (CurXp >= NeedXp)
            {
                CurXp -= NeedXp;
                Level++;
                PendingLevelUps++;
                OnLevelUp();
            }
            PublishXp();
        }

        private void OnLevelUp()
        {
            if (_player != null && _player.Stability != null) _player.Stability.Heal(settings.LevelUpHeal);
            if (levelText != null) levelText.ShowText(string.Format(settings.VersionFormat, Level), levelTextColor);
            SoundManager.Play(SoundType.LevelUp);
            EventBus<LevelUpEvent>.Publish(new LevelUpEvent(Level));
        }

        public bool ConsumePending()
        {
            if (PendingLevelUps <= 0) return false;
            PendingLevelUps--;
            return true;
        }

        public void ClearPending() => PendingLevelUps = 0;

        public void ResetLevel()
        {
            CurXp = 0;
            Level = 0;
            PendingLevelUps = 0;
            PublishXp();
        }

        private void PublishXp() => EventBus<XpChangedEvent>.Publish(new XpChangedEvent(CurXp, NeedXp, Level));

        [ContextMenu("Test Xp +10")]
        private void TestXp() => AddXp(10);
    }
}
