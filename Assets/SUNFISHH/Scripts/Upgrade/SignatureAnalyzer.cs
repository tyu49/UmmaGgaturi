using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using TYU.Script;
using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    public class SignatureAnalyzer : MonoBehaviour
    {
        [SerializeField] private SignatureSettingsSO settings;

        private static SignatureAnalyzer _active;
        private readonly Dictionary<EnemyDataSO, int> _kills = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _active = null;

        public static float DamageMultiplierOf(EnemyDataSO data) => _active != null ? _active.GetDamageMultiplier(data) : 1f;
        public static float TakenMultiplierOf(EnemyDataSO data) => _active != null ? _active.GetTakenMultiplier(data) : 1f;

        private void OnEnable()
        {
            _active = this;
            EventBus<EnemyKilledEvent>.Subscribe(HandleEnemyKilled);
        }

        private void OnDisable()
        {
            if (_active == this) _active = null;
            EventBus<EnemyKilledEvent>.Unsubscribe(HandleEnemyKilled);
        }

        private void HandleEnemyKilled(EnemyKilledEvent e)
        {
            if (e.Enemy != null) AddKill(e.Enemy.Data);
        }

        public int GetKills(EnemyDataSO data) => data != null && _kills.TryGetValue(data, out int count) ? count : 0;

        public int GetTier(EnemyDataSO data)
        {
            if (settings == null) return 0;
            return Mathf.Min(GetKills(data) / settings.KillsPerTier, settings.MaxTier);
        }

        public float GetDamageMultiplier(EnemyDataSO data) =>
            settings == null ? 1f : 1f + GetTier(data) * settings.DamageBonusPerTier;

        public float GetTakenMultiplier(EnemyDataSO data) =>
            settings == null ? 1f : Mathf.Max(0f, 1f - GetTier(data) * settings.DamageReducePerTier);

        public void AddKill(EnemyDataSO data)
        {
            if (data == null || settings == null) return;

            int kills = GetKills(data) + 1;
            _kills[data] = kills;
            if (kills % settings.KillsPerTier != 0) return;

            int tier = kills / settings.KillsPerTier;
            if (tier > settings.MaxTier) return;

            string enemyName = string.IsNullOrEmpty(data.DisplayName) ? data.EnemyName : data.DisplayName;
            int percent = Mathf.RoundToInt(tier * settings.DamageBonusPerTier * 100f);
            string message = string.Format(settings.NoticeFormat, enemyName, percent);
            EventBus<SignatureAnalyzedEvent>.Publish(new SignatureAnalyzedEvent(data, tier, message));
        }

        public void ResetAll() => _kills.Clear();
    }
}
