using System.Collections;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public sealed class BonziBoss : AbstractEnemy, IStageBoss
    {
        [Header("Pose")]
        [SerializeField] private Image face;
        [SerializeField] private Sprite idlePose;
        [SerializeField] private Sprite deadPose;
        [SerializeField] private float poseTime = 0.8f;

        private float _hpRate = 1f;
        private float _poseUntil;
        private BonziMoveState _move;
        private BananaPattern _bananaPattern;
        private Coroutine _jumpRoutine;
        private float _nextJumpAt = float.PositiveInfinity;
        private Vector3 _baseScale = Vector3.one;

        public BonziPatternRunner Patterns { get; private set; }
        public float Danger01 { get; private set; }
        public bool IsJumping => _jumpRoutine != null;

        protected override void Awake()
        {
            base.Awake();
            Patterns = GetComponentInChildren<BonziPatternRunner>(true);
            _bananaPattern = GetComponentInChildren<BananaPattern>(true);
            _baseScale = transform.localScale;
            Died += HandleDied;
        }

        private void OnDisable()
        {
            StopJump();
        }

        protected override void Update()
        {
            base.Update();

            if (_poseUntil > 0f && Time.time >= _poseUntil && !IsDead)
            {
                _poseUntil = 0f;
                if (face != null && idlePose != null) face.sprite = idlePose;
            }

            TickWindowJump();
        }

        public void ShowPose(Sprite pose)
        {
            if (face == null || pose == null || IsDead) return;
            face.sprite = pose;
            _poseUntil = Time.time + poseTime;
        }

        private void HandleDied(AbstractEnemy enemy)
        {
            StopJump();
            if (face != null && deadPose != null) face.sprite = deadPose;
        }

        public void Begin(StageContext context, BoxCollider2D range)
        {
            StopJump();
            _baseScale = transform.localScale;

            var settings = Patterns != null ? Patterns.Settings : null;
            float danger01 = context.Danger01;
            _hpRate = settings != null ? Mathf.Lerp(1f, settings.MaxHpRate, danger01) : 1f;

            Init(range, context.Player != null ? context.Player.transform : null);
            BindTarget(context.Player);
            SetDangerScale(danger01);
            if (Patterns != null) Patterns.Begin(this, context);
            if (_bananaPattern == null) _bananaPattern = GetComponentInChildren<BananaPattern>(true);
            ScheduleNextJump();
        }

        public void End()
        {
            StopJump();
            _nextJumpAt = float.PositiveInfinity;
            if (Patterns == null) return;
            Patterns.StopAll();
            Patterns.ClearAll();
        }

        public void SetDangerScale(float danger01)
        {
            Danger01 = Mathf.Clamp01(danger01);
            var settings = Patterns != null ? Patterns.Settings : null;
            if (settings == null) return;
            SetAttackRate(Mathf.Lerp(1f, settings.MaxDamageRate, Danger01), Mathf.Lerp(1f, settings.MinCooldownRate, Danger01));
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            _move = new BonziMoveState(this, machine, "Idle");
            machine.AddState(EnemyStateType.Idle, _move);
            machine.AddState(EnemyStateType.Chase, _move);
            machine.AddState(EnemyStateType.Attack, _move);
        }

        public override bool PerformAttack() => false;

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage / _hpRate, hitFrom, false, isCritical);
        }

        private void TickWindowJump()
        {
            if (IsDead || IsJumping || Patterns == null || !Patterns.IsRunning)
                return;

            // 창이 최대화된 동안에는 점프 이동을 하지 않습니다.
            if (AbstractWindow.MaxRange != null)
                return;

            if (Time.time < _nextJumpAt)
                return;

            var nextRange = Patterns.RandomRange(exclude: Range);
            if (nextRange == null)
            {
                ScheduleNextJump();
                return;
            }

            _jumpRoutine = StartCoroutine(JumpToWindowRoutine(nextRange));
        }

        private IEnumerator JumpToWindowRoutine(BoxCollider2D targetRange)
        {
            SoundManager.Play(SoundType.BonziJump);
            var settings = Patterns != null ? Patterns.Settings : null;
            float duration = settings != null && settings.JumpDuration > 0f ? settings.JumpDuration : 1.1f;
            float baseArcHeight = settings != null && settings.JumpArcHeight > 0f ? settings.JumpArcHeight : 140f;
            float scaleBoost = settings != null && settings.JumpScaleBoost > 0f ? settings.JumpScaleBoost : 0.28f;
            int throwCount = settings != null && settings.JumpBananaCount > 0 ? settings.JumpBananaCount : 3;

            Vector2 startPos = transform.position;
            Transform jumpLayer = Patterns != null && Patterns.EffectLayer != null
                ? Patterns.EffectLayer
                : transform.parent;

            // 점프 중 다른 창 뒤로 가려지지 않도록 일시적으로 상위 레이어로 올려 뛰어넘습니다.
            if (jumpLayer != null && transform.parent != jumpLayer)
            {
                transform.SetParent(jumpLayer, worldPositionStays: true);
                transform.SetAsLastSibling();
            }

            Vector3 airBaseScale = transform.localScale;
            float scaleRef = Range != null ? Mathf.Max(Mathf.Abs(Range.transform.lossyScale.y), 0.1f) : 1f;
            float arcHeight = baseArcHeight * scaleRef;

            int thrown = 0;
            for (float elapsed = 0f; elapsed < duration;)
            {
                if (IsDead || Patterns == null || !Patterns.IsRunning)
                {
                    StopJump();
                    yield break;
                }

                // 점프 도중 플레이어가 창을 최대화하면 보스가 숨겨진 창에 갇히지 않도록 최대화 창으로 착지 목표를 보정합니다.
                if (AbstractWindow.MaxRange != null)
                    targetRange = AbstractWindow.MaxRange;
                else if (targetRange == null || !targetRange.gameObject.activeInHierarchy)
                    targetRange = Range;

                if (targetRange == null)
                {
                    StopJump();
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                float arc = Mathf.Sin(t * Mathf.PI) * arcHeight;
                Vector2 endPos = GetWorldRect(targetRange).center;

                SetPosition(Vector2.Lerp(startPos, endPos, eased) + Vector2.up * arc);
                transform.localScale = airBaseScale * (1f + Mathf.Sin(t * Mathf.PI) * scaleBoost);

                // 점프 체공 동안 바나나를 3회 나눠서(약 21% / 50% / 79% 시점) 플레이어에게 투척합니다.
                while (thrown < throwCount && t >= (thrown + 0.75f) / (throwCount + 0.5f))
                {
                    if (_bananaPattern != null)
                        _bananaPattern.ThrowSingleBanana();
                    thrown++;
                }

                yield return null;
            }

            // 착지 전 남은 투척이 있으면 마무리합니다.
            while (thrown < throwCount)
            {
                if (_bananaPattern != null)
                    _bananaPattern.ThrowSingleBanana();
                thrown++;
            }

            LandOnWindow(targetRange);
            _jumpRoutine = null;
            ScheduleNextJump();
        }

        private void LandOnWindow(BoxCollider2D targetRange)
        {
            if (targetRange == null)
                return;

            SoundManager.Play(SoundType.BonziLand);
            Transform window = targetRange.transform.parent != null ? targetRange.transform.parent : targetRange.transform;
            transform.SetParent(window, worldPositionStays: true);
            transform.SetAsLastSibling();
            transform.localScale = _baseScale;
            ChangeRange(targetRange);
            SetPosition(GetWorldRect(targetRange).center);
            _move?.ResetDestination();
        }

        private void StopJump()
        {
            if (_jumpRoutine != null)
            {
                StopCoroutine(_jumpRoutine);
                _jumpRoutine = null;
            }

            if (Range != null)
            {
                Transform window = Range.transform.parent != null ? Range.transform.parent : Range.transform;
                if (window != null && transform.parent != window)
                    transform.SetParent(window, worldPositionStays: true);
            }

            transform.localScale = _baseScale;
        }

        private void ScheduleNextJump()
        {
            var settings = Patterns != null ? Patterns.Settings : null;
            float min = settings != null && settings.JumpIntervalMin > 0f ? settings.JumpIntervalMin : 5f;
            float max = settings != null && settings.JumpIntervalMax >= min ? settings.JumpIntervalMax : Mathf.Max(min, 7f);
            _nextJumpAt = Time.time + Random.Range(min, max);
        }
    }
}
