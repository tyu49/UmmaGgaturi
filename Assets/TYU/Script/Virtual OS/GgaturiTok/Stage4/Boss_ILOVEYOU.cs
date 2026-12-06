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
        private ILoveYouAttackPattern _previousFollowUp;
        private int _followUpsBeforeVolley;
        private float _nextPatternStrength = 1f;
        private Color _normalColor;

        public PlayerAgent Player { get; private set; }
        public ILoveYouAttackPattern ActivePattern { get; private set; }
        public float PatternStrength { get; private set; } = 1f;

        public event Action<ILoveYouAttackPattern> PatternStarted;
        // The second argument is false when the pattern was cancelled.
        public event Action<ILoveYouAttackPattern, bool> PatternEnded;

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
            foreach (var pattern in followUpPatterns)
            {
                if (pattern != null && pattern != loveLetterVolley && !_followUps.Contains(pattern))
                    _followUps.Add(pattern);
            }

            _remainingFollowUps.Clear();
            _previousFollowUp = null;
            _followUpsBeforeVolley = 0;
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

            if (ActivePattern != null)
                ActivePattern.Cancel();

            ResetPatternStrength();
        }

        internal void SetVolleyResult(int parriedCount)
        {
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
            }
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
            if (moodGraphic == null)
                return;

            if (strength > 1f)
                moodGraphic.color = new Color32(255, 88, 111, 255);
            else if (strength < 1f)
                moodGraphic.color = new Color32(116, 190, 255, 255);
            else
                moodGraphic.color = _normalColor;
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
