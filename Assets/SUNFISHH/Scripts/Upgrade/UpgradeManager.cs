using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.System;
using TYU.Script;
using UnityEngine;

namespace SUNFISHH.Scripts.Upgrade
{
    public class UpgradeManager : MonoBehaviour
    {
        [SerializeField] private UpgradeSettingsSO settings;
        [SerializeField] private PlayerAgent player;
        [SerializeField] private SignatureAnalyzer signature;
        [SerializeField] private VirusDangerController danger;

        public static float AttackMultiplier { get; private set; } = 1f;

        private readonly Dictionary<UpgradeType, int> _ranks = new();
        private readonly List<UpgradeDataSO> _candidates = new();
        private StabilityModule _stability;
        private CloneWeapon _clone;
        private FirewallWeapon _firewall;
        private PlayerLevel _level;
        private bool _needReset;

        public UpgradeSettingsSO Settings => settings;
        public PlayerLevel Level => _level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => AttackMultiplier = 1f;

        private void Awake()
        {
            AttackMultiplier = 1f;
            if (player == null) player = FindAnyObjectByType<PlayerAgent>();
            if (signature == null) signature = FindAnyObjectByType<SignatureAnalyzer>();
            if (danger == null) danger = FindAnyObjectByType<VirusDangerController>();
        }

        private void Start()
        {
            if (player == null) return;
            _stability = player.Stability;
            _clone = player.GetWeapon<CloneWeapon>();
            _firewall = player.GetWeapon<FirewallWeapon>();
            if (!player.TryGetComponent(out _level)) _level = FindAnyObjectByType<PlayerLevel>();
            if (_stability != null) _stability.OnStabilityChanged += HandleStabilityChanged;
        }

        private void OnEnable() => EventBus<CombatEndEvent>.Subscribe(HandleCombatEnd);

        private void OnDisable() => EventBus<CombatEndEvent>.Unsubscribe(HandleCombatEnd);

        private void OnDestroy()
        {
            AttackMultiplier = 1f;
            if (_stability != null) _stability.OnStabilityChanged -= HandleStabilityChanged;
        }

        public int GetRank(UpgradeType type) => _ranks.TryGetValue(type, out int rank) ? rank : 0;

        public bool IsAvailable(UpgradeDataSO data)
        {
            if (data == null || data.IsMaxed(GetRank(data.Id))) return false;
            if (data.Condition == UpgradeCondition.StabilityBelowRatio)
                return _stability != null && (float)_stability.CurStability / _stability.MaxStability < data.ConditionValue;
            return true;
        }

        public void PickChoices(List<UpgradeDataSO> result)
        {
            result.Clear();
            if (settings == null) return;

            _candidates.Clear();
            foreach (var data in settings.Upgrades)
                if (IsAvailable(data) && !_candidates.Contains(data)) _candidates.Add(data);

            int count = Mathf.Min(settings.ChoiceCount, _candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int pick = Random.Range(i, _candidates.Count);
                (_candidates[i], _candidates[pick]) = (_candidates[pick], _candidates[i]);
                result.Add(_candidates[i]);
            }

            if (result.Count == 0 && settings.ForceRecoveryWhenEmpty)
            {
                var recovery = settings.Upgrades.Find(u => u != null && u.Id == UpgradeType.FullRecovery);
                if (recovery != null) result.Add(recovery);
            }
        }

        public void Apply(UpgradeDataSO data)
        {
            if (data == null) return;

            int rank = GetRank(data.Id) + 1;
            if (!data.IsUnlimited) rank = Mathf.Min(rank, data.MaxRank);
            _ranks[data.Id] = rank;

            ApplyValue(data, rank, true);
            EventBus<UpgradeAppliedEvent>.Publish(new UpgradeAppliedEvent(data, rank, GetValueText(data, false)));
        }

        private void ApplyValue(UpgradeDataSO data, int rank, bool heal)
        {
            float add = rank * data.ValuePerRank;
            switch (data.Id)
            {
                case UpgradeType.AttackPower:
                    AttackMultiplier = 1f + add;
                    break;
                case UpgradeType.MaxStability:
                    if (_stability == null) break;
                    _stability.SetMaxStability(_stability.BaseMaxStability + Mathf.RoundToInt(add));
                    if (heal) _stability.Heal(Mathf.RoundToInt(data.ValuePerRank));
                    break;
                case UpgradeType.CloneCount:
                    if (_clone != null) _clone.SetMaxCount(_clone.BaseMaxCount + Mathf.RoundToInt(add));
                    break;
                case UpgradeType.CloneHp:
                    if (_clone != null) _clone.SetCloneMaxHp(_clone.BaseCloneMaxHp + add);
                    break;
                case UpgradeType.FirewallCount:
                    if (_firewall != null) _firewall.SetMaxCount(_firewall.BaseMaxCount + Mathf.RoundToInt(add));
                    break;
                case UpgradeType.FirewallDuration:
                    if (_firewall != null) _firewall.SetDuration(_firewall.BaseDuration + add);
                    break;
                case UpgradeType.FullRecovery:
                    if (heal && _stability != null) _stability.Heal(_stability.MaxStability);
                    break;
            }
        }

        // next: 한 단계 올렸을 때 값
        public string GetValueText(UpgradeDataSO data, bool next)
        {
            int rank = GetRank(data.Id) + (next ? 1 : 0);
            float add = rank * data.ValuePerRank;
            float value = data.Id switch
            {
                UpgradeType.AttackPower => add * 100f,
                UpgradeType.MaxStability => (_stability != null ? _stability.BaseMaxStability : 0) + add,
                UpgradeType.CloneCount => (_clone != null ? _clone.BaseMaxCount : 0) + add,
                UpgradeType.CloneHp => (_clone != null ? _clone.BaseCloneMaxHp : 0f) + add,
                UpgradeType.FirewallCount => (_firewall != null ? _firewall.BaseMaxCount : 0) + add,
                UpgradeType.FirewallDuration => (_firewall != null ? _firewall.BaseDuration : 0f) + add,
                UpgradeType.FullRecovery => _stability == null ? 0 : next ? _stability.MaxStability : _stability.CurStability,
                _ => add
            };
            return string.Format(data.CurrentFormat, value.ToString("0.#"));
        }

        private void HandleCombatEnd(CombatEndEvent e)
        {
            if (settings == null) return;

            if (!e.IsClear)
            {
                _needReset = settings.ResetOnRestart;
                return;
            }

            if (_stability != null) _stability.Heal(settings.CombatClearHeal);
            if (danger != null) danger.AddDanger(-settings.CombatClearDangerReduce);
            if (!settings.KeepBetweenStages) ResetAll();
        }

        // 패배 후 안정성이 다시 채워지면(재시작) 초기화
        private void HandleStabilityChanged(int cur, int max)
        {
            if (!_needReset || cur <= 0) return;
            _needReset = false;
            ResetAll();
        }

        [ContextMenu("Reset All")]
        public void ResetAll()
        {
            _ranks.Clear();
            AttackMultiplier = 1f;

            if (_clone != null)
            {
                _clone.SetMaxCount(_clone.BaseMaxCount);
                _clone.SetCloneMaxHp(_clone.BaseCloneMaxHp);
            }

            if (_firewall != null)
            {
                _firewall.SetMaxCount(_firewall.BaseMaxCount);
                _firewall.SetDuration(_firewall.BaseDuration);
            }

            if (_stability != null)
            {
                _stability.SetMaxStability(_stability.BaseMaxStability);
                _stability.ResetStability();
            }

            if (_level != null) _level.ResetLevel();
            if (signature != null) signature.ResetAll();
        }
    }
}
