using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class Boss_ILOVEYOU : AbstractEnemy
    {
        [SerializeField] private ILoveYouAttackPattern loveLetterVolley;
        [SerializeField] private ILoveYouAttackPattern[] followUpPatterns = new ILoveYouAttackPattern[4];
        [SerializeField] private UnityEngine.UI.Graphic moodGraphic;

        private readonly List<ILoveYouAttackPattern> _followUps = new();
        private readonly List<ILoveYouAttackPattern> _remainingFollowUps = new();
        private ILoveYouAttackPattern _concurrentCorruption;
        private ILoveYouAttackPattern _previousFollowUp;
        private int _followUpsBeforeVolley;
        private float _nextPatternStrength = 1f;
        private Color _normalColor;

        public enum BossMood
        {
            Normal,
            Weakened,
            Enraged
        }

        public PlayerAgent Player { get; private set; }
        public ILoveYouAttackPattern ActivePattern { get; private set; }
        public ILoveYouAttackPattern ActiveConcurrentPattern { get; private set; }
        public float PatternStrength { get; private set; } = 1f;
        public int LastParriedCount { get; private set; }
        public BossMood CurrentMood { get; private set; } = BossMood.Normal;

        public event Action<ILoveYouAttackPattern> PatternStarted;
        // The second argument is false when the pattern was cancelled.
        public event Action<ILoveYouAttackPattern, bool> PatternEnded;
        public event Action<BossMood> MoodChanged;
        public event Action<Vector2> Damaged;

        protected override void Awake()
        {
            base.Awake();
            if (moodGraphic != null)
                _normalColor = moodGraphic.color;
            Died += OnBossDied;
        }

        public bool BeginBattle(BoxCollider2D range, PlayerAgent player)
        {
            if (Player != null || !isActiveAndEnabled || Data == null || range == null || !range.isActiveAndEnabled
                || player == null || !player.isActiveAndEnabled || player.IsDead
                || loveLetterVolley == null || !loveLetterVolley.isActiveAndEnabled)
                return false;

            _followUps.Clear();
            _concurrentCorruption = null;
            foreach (var pattern in followUpPatterns)
            {
                if (pattern == null || pattern == loveLetterVolley)
                    continue;

                // 대화창 오염은 러브레터를 제외한 다른 후속 공격과 동시 발동할 수 있도록 분리 보관합니다.
                if (pattern is ChatCorruptionPattern && _concurrentCorruption == null)
                {
                    _concurrentCorruption = pattern;
                    continue;
                }

                if (!_followUps.Contains(pattern))
                    _followUps.Add(pattern);
            }

            // 만약 대화창 오염 외 다른 후속 패턴이 없다면 기본 목록에 유지합니다.
            if (_followUps.Count == 0 && _concurrentCorruption != null)
            {
                _followUps.Add(_concurrentCorruption);
                _concurrentCorruption = null;
            }

            _remainingFollowUps.Clear();
            _previousFollowUp = null;
            _followUpsBeforeVolley = 0;
            LastParriedCount = 0;
            ResetPatternStrength();
            Init(range, player.transform);
            BindTarget(player);
            Player = player;
            player.Stability.OnDead += StopPatterns;
            return true;
        }

        public void StopPatterns()
        {
            if (Player != null)
            {
                Player.Stability.OnDead -= StopPatterns;
                UnbindTarget(Player);
                Player = null;
            }

            CancelConcurrentPattern();

            if (ActivePattern != null)
                ActivePattern.Cancel();

            LastParriedCount = 0;
            ResetPatternStrength();
        }

        internal void SetVolleyResult(int parriedCount)
        {
            LastParriedCount = Mathf.Max(0, parriedCount);
            _nextPatternStrength = parriedCount >= 3 ? 0.8f : 1.25f;
            SetMood(_nextPatternStrength);
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Idle, new PatternState(this, machine));
            machine.AddState(EnemyStateType.Chase, new PatternState(this, machine));
        }

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage, hitFrom, interrupt && ActivePattern == null, isCritical);
            Damaged?.Invoke(hitFrom);
        }

        private void RunNextPattern()
        {
            if (Player == null || ActivePattern != null)
                return;

            var pattern = NextPattern();
            if (pattern == null)
            {
                StopPatterns();
                return;
            }

            // 러브레터 공격 시작 시 진행 중인 대화창 오염은 반드시 중단하여 겹치지 않도록 보장합니다.
            if (pattern == loveLetterVolley)
                CancelConcurrentPattern();

            ActivePattern = pattern;
            if (pattern != loveLetterVolley)
            {
                PatternStrength = _nextPatternStrength;
                _nextPatternStrength = 1f;
            }

            pattern.Started += OnPatternStarted;
            pattern.Ended += OnPatternEnded;
            if (!pattern.TryStart(this))
            {
                UnsubscribeFromPattern(pattern);
                StopPatterns();
                return;
            }

            // 러브레터 이외의 공격 발동 시 대화창 오염을 동시 발동할 수 있습니다.
            if (pattern != loveLetterVolley)
                TryStartConcurrentCorruption();
        }

        private void TryStartConcurrentCorruption()
        {
            if (_concurrentCorruption == null || !_concurrentCorruption.isActiveAndEnabled || ActiveConcurrentPattern != null)
                return;

            // 매 후속 패턴마다 약 65% 확률로 대화창 오염을 동시 발동(또는 마지막 후속 턴에 미발동이면 높게 유도)
            bool shouldTrigger = _followUpsBeforeVolley == 0 ? UnityEngine.Random.value < 0.75f : UnityEngine.Random.value < 0.55f;
            if (!shouldTrigger)
                return;

            ActiveConcurrentPattern = _concurrentCorruption;
            _concurrentCorruption.Ended += OnConcurrentPatternEnded;
            if (!_concurrentCorruption.TryStart(this))
            {
                _concurrentCorruption.Ended -= OnConcurrentPatternEnded;
                ActiveConcurrentPattern = null;
                return;
            }

            PatternStarted?.Invoke(ActivePattern);
        }

        private void CancelConcurrentPattern()
        {
            if (ActiveConcurrentPattern == null)
                return;

            var concurrent = ActiveConcurrentPattern;
            concurrent.Ended -= OnConcurrentPatternEnded;
            ActiveConcurrentPattern = null;
            concurrent.Cancel();
        }

        private void OnConcurrentPatternEnded(ILoveYouAttackPattern pattern, bool completed)
        {
            pattern.Ended -= OnConcurrentPatternEnded;
            if (ActiveConcurrentPattern == pattern)
                ActiveConcurrentPattern = null;
        }

        private ILoveYouAttackPattern NextPattern()
        {
            if (_followUpsBeforeVolley == 0)
            {
                _followUpsBeforeVolley = Mathf.Min(2, _followUps.Count);
                return loveLetterVolley;
            }

            if (_remainingFollowUps.Count == 0)
                _remainingFollowUps.AddRange(_followUps);

            int previousIndex = _remainingFollowUps.Count > 1 ? _remainingFollowUps.IndexOf(_previousFollowUp) : -1;
            int availableCount = _remainingFollowUps.Count - (previousIndex >= 0 ? 1 : 0);
            int index = UnityEngine.Random.Range(0, availableCount);
            if (previousIndex >= 0 && index >= previousIndex)
                index++;

            var pattern = _remainingFollowUps[index];
            _remainingFollowUps.RemoveAt(index);
            _previousFollowUp = pattern;
            _followUpsBeforeVolley--;
            return pattern;
        }

        private void OnPatternStarted(ILoveYouAttackPattern pattern) => PatternStarted?.Invoke(pattern);

        private void OnPatternEnded(ILoveYouAttackPattern pattern, bool completed)
        {
            UnsubscribeFromPattern(pattern);
            if (!completed)
                StopPatterns();
            else if (pattern != loveLetterVolley)
                ResetPatternStrength();

            PatternEnded?.Invoke(pattern, completed);
        }

        private void ResetPatternStrength()
        {
            _nextPatternStrength = 1f;
            PatternStrength = 1f;
            SetMood(PatternStrength);
        }

        private void SetMood(float strength)
        {
            CurrentMood = strength > 1f
                ? BossMood.Enraged
                : strength < 1f ? BossMood.Weakened : BossMood.Normal;

            if (moodGraphic != null)
            {
                if (strength > 1f)
                    moodGraphic.color = new Color32(255, 88, 111, 255);
                else if (strength < 1f)
                    moodGraphic.color = new Color32(116, 190, 255, 255);
                else
                    moodGraphic.color = _normalColor;
            }

            MoodChanged?.Invoke(CurrentMood);
        }

        private void UnsubscribeFromPattern(ILoveYouAttackPattern pattern)
        {
            pattern.Started -= OnPatternStarted;
            pattern.Ended -= OnPatternEnded;
            ActivePattern = null;
        }

        private void OnBossDied(AbstractEnemy _) => StopPatterns();

        private void OnDisable() => StopPatterns();

        private sealed class PatternState : EnemyState
        {
            private readonly Boss_ILOVEYOU _boss;

            public PatternState(Boss_ILOVEYOU boss, EnemyStateMachine machine) : base(boss, machine, "Idle")
            {
                _boss = boss;
            }

            public override void UpdateState() => _boss.RunNextPattern();
        }
    }
}
