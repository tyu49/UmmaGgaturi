using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Status;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public abstract class AbstractEnemy : AbstractAgent
    {
        [Header("Data")]
        [SerializeField] private EnemyDataSO data;
        public EnemyDataSO Data => data;

        [Header("Window Range")]
        [SerializeField] private LayerMask rangeLayer;

        [Header("Scene Test")]
        [SerializeField] private bool initOnStart;

        [Header("Feedback")]
        private FeedbackPlayer _hitFeedback;
        private FeedbackPlayer _deadFeedback;
        private FeedbackPlayer _healFeedback;

        public float Hp { get; private set; }
        public float MaxHp { get; private set; } // 위험도 배율 적용된 최대 체력
        public bool IsDead { get; private set; }
        public bool KilledByPlayer { get; private set; }
        public Transform TargetTrm { get; private set; }
        public BoxCollider2D Range { get; private set; }
        public Animator AnimCompo { get; private set; }
        public EnemyStateMachine StateMachine { get; private set; }
        public float LastAttackTime { get; set; } = float.NegativeInfinity;
        public Vector2 LastHitDir { get; private set; }
        public StatusEffectModule Status { get; private set; }
        public float SpawnTime { get; private set; }

        public bool CanAttack => Time.time >= LastAttackTime + data.AttackCoolTime * _coolTimeRate;
        public int AttackDamage => Mathf.RoundToInt(data.AttackDamage * _damageRate);

        public event Action<AbstractEnemy, int> Attacked;   
        public event Action<AbstractEnemy> Died;
        public event Action<AbstractEnemy> ProliferateRequested; 

        private bool _proliferated;
        private float _damageRate = 1f;
        private float _coolTimeRate = 1f;
        private Transform _mainTarget;

        private Action<AbstractEnemy> _despawnHandler;
        private readonly HashSet<int> _animBoolParams = new();
        private readonly List<BoxCollider2D> _otherRanges = new();
        private readonly List<AbstractWindow> _otherWindows = new();
        private int _cachedSiblingCount = -1;
        private AbstractWindow _myWindow;
        private Collider2D _collider;

        #region 초기화

        protected override void Awake()
        {
            base.Awake();
            _collider = GetComponent<Collider2D>();
            _hitFeedback = GetComponentInChildren<FeedbackPlayer>();
            _deadFeedback = FindFeedback("DeadFeedback"); 
            _healFeedback = FindFeedback("HealFeedback");
            if (!TryGetComponent(out StatusEffectModule status)) status = gameObject.AddComponent<StatusEffectModule>();
            Status = status;
            Status.OnBurnTick += HandleBurnTick;
        }

        private void OnDestroy()
        {
            if (Status != null) Status.OnBurnTick -= HandleBurnTick;
        }

        private void HandleBurnTick(float damage) => TakeDamage(damage, transform.position, false);

        private FeedbackPlayer FindFeedback(string childName)
        {
            var child = transform.Find(childName);
            return child != null ? child.GetComponent<FeedbackPlayer>() : null;
        }

        public void Init(BoxCollider2D range, Transform target)
        {
            if (data == null)
            {
                Debug.LogError($"[{name}] EnemyDataSO가 비어있음");
                return;
            }

            Range = range;
            _myWindow = range != null ? range.GetComponentInParent<AbstractWindow>(true) : null;
            _mainTarget = target;
            TargetTrm = target;
            Hp = MaxHp = data.MaxHp;
            IsDead = false;
            KilledByPlayer = false;
            LastAttackTime = float.NegativeInfinity;
            SpawnTime = Time.time;
            _proliferated = false;
            Status.Clear();

            CacheAnimator();

            StateMachine = new EnemyStateMachine();
            SetUpStates(StateMachine);
            StateMachine.Initialize(EnemyStateType.Idle);

            SetPosition(ClampInRange(transform.position));
        }
        
        // 체력 유지한 채 다른 창으로 (보스 이동용)
        public void ChangeRange(BoxCollider2D range)
        {
            Range = range;
            _myWindow = range != null ? range.GetComponentInParent<AbstractWindow>(true) : null;
            _cachedSiblingCount = -1;
        }

        protected virtual void SetUpStates(EnemyStateMachine machine)
        {
            machine.AddState(EnemyStateType.Idle, new EnemyIdleState(this, machine, "Idle"));
            machine.AddState(EnemyStateType.Chase, new EnemyChaseState(this, machine, "Chase"));
            machine.AddState(EnemyStateType.Attack, new EnemyAttackState(this, machine, "Attack"));
            machine.AddState(EnemyStateType.Hit, new EnemyHitState(this, machine, "Hit"));
            machine.AddState(EnemyStateType.Dead, new EnemyDeadState(this, machine, "Dead"));
        }

        protected virtual void Start()
        {
            if (!initOnStart || StateMachine != null) return;

            var range = FindWindowRange(transform, RangeMask);
            var player = FindAnyObjectByType<PlayerAgent>();
            if (range == null)
            {
                Debug.LogWarning($"[{name}] 부모 창에서 Range 콜라이더를 못 찾음");
                return;
            }
            Init(range, player != null ? player.transform : null);
            BindTarget(player);
        }
        
        public void BindTarget(PlayerAgent player)
        {
            if (player == null) return;
            Attacked -= player.OnEnemyAttacked;
            Attacked += player.OnEnemyAttacked;
        }

        public void UnbindTarget(PlayerAgent player)
        {
            if (player == null) return;
            Attacked -= player.OnEnemyAttacked;
        }

        private void CacheAnimator()
        {
            AnimCompo = GetComponentInChildren<Animator>();
            _animBoolParams.Clear();
            if (AnimCompo == null || AnimCompo.runtimeAnimatorController == null) return;

            foreach (var p in AnimCompo.parameters)
                if (p.type == AnimatorControllerParameterType.Bool)
                    _animBoolParams.Add(p.nameHash);
        }

        #endregion

        protected virtual void Update()
        {
            if (StateMachine == null) return;
            if (Range == null) return; 
            
            if (_collider != null) _collider.enabled = !AbstractWindow.IsBlockedBy(_myWindow);

            if (!IsDead && Status.IsStunned) return;

            if (!IsDead) RefreshTarget();
            StateMachine.CurrentState.UpdateState();
            CheckProliferate();
            
            SetPosition(ClampInRange(transform.position));
        }

        #region 창 범위

        public int RangeMask => rangeLayer.value != 0 ? rangeLayer.value : LayerMask.GetMask("Range");

        public Vector2 ClampInRange(Vector2 pos)
        {
            if (Range == null) return pos;
            return ClampInRect(GetWorldRect(Range), pos);
        }

        public Vector2 RandomPointInRange()
        {
            if (Range == null) return transform.position;

            Rect r = GetWorldRect(Range);
            Vector2 pad = _rangeOffset;
            var p = new Vector2(
                UnityEngine.Random.Range(r.xMin + pad.x, r.xMax - pad.x),
                UnityEngine.Random.Range(r.yMin + pad.y, r.yMax - pad.y));
            return ClampInRange(p);
        }
        
        public bool IsInMyWindow(Vector2 point)
        {
            if (Range == null || !GetWorldRect(Range).Contains(point)) return false;
            if (AbstractWindow.IsBlockedBy(_myWindow)) return false;

            Transform myWindow = WindowOf(Range);
            RefreshOtherRanges(myWindow);

            for (int i = 0; i < _otherRanges.Count; ++i)
            {
                var other = _otherRanges[i];
                if (other == null || !other.gameObject.activeInHierarchy) continue; // 닫힌 창 무시
                if (!IsAbove(WindowOf(other), myWindow)) continue;
                if (_otherWindows[i] != null && _otherWindows[i].IsMax) return false; // 위 창이 최대화됨
                if (GetWorldRect(other).Contains(point)) return false;
            }
            return true;
        }
        
        private void RefreshOtherRanges(Transform myWindow)
        {
            Transform parent = myWindow.parent;
            if (parent == null || parent.childCount == _cachedSiblingCount) return;

            _cachedSiblingCount = parent.childCount;
            _otherRanges.Clear();
            _otherWindows.Clear();
            int mask = RangeMask;

            foreach (Transform sibling in parent)
            {
                if (sibling == myWindow) continue;
                foreach (var col in sibling.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if ((mask & (1 << col.gameObject.layer)) == 0) continue;
                    _otherRanges.Add(col);
                    _otherWindows.Add(sibling.GetComponentInChildren<AbstractWindow>(true));
                    break;
                }
            }
        }
        
        private static Transform WindowOf(Collider2D col)
        {
            return col.transform.parent != null ? col.transform.parent : col.transform;
        }
        
        private static bool IsAbove(Transform a, Transform b)
        {
            if (a == b || a.parent != b.parent) return false;
            return a.GetSiblingIndex() > b.GetSiblingIndex();
        }
        
        public static BoxCollider2D FindWindowRange(Transform from, int mask)
        {
            for (Transform t = from; t != null; t = t.parent)
            {
                foreach (var col in t.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (col.transform == from || col.transform.IsChildOf(from)) continue; // 자기 자신 제외
                    if ((mask & (1 << col.gameObject.layer)) != 0) return col;
                }
            }
            return null;
        }

        #endregion

        #region 이동
        
        public bool MoveToward(Vector2 destination)
        {
            Vector2 cur = transform.position;
            Vector2 dest = ClampInRange(destination);
            Vector2 diff = dest - cur;

            float arrive = data.ArriveDistance;
            if (diff.sqrMagnitude <= arrive * arrive) return true;

            FaceTo(dest);
            SetPosition(Vector2.MoveTowards(cur, dest, data.MoveSpeed * Status.SpeedMultiplier * Time.deltaTime));
            return ((Vector2)transform.position - dest).sqrMagnitude <= arrive * arrive;
        }
        
        public void FaceTo(Vector2 lookPos)
        {
            if (renderCompo == null) return;
            renderCompo.Flip(lookPos.x - transform.position.x);
        }

        public void SetPosition(Vector2 pos)
        {
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        #endregion

        #region 타겟
        
        private void RefreshTarget()
        {
            TargetTrm = _mainTarget;
            if (IsDetectable(_mainTarget)) return;

            float best = float.MaxValue;
            foreach (var clone in CloneUnit.Actives)
            {
                if (!clone.IsAlive || !IsDetectable(clone.transform)) continue;

                float sqr = (clone.transform.position - transform.position).sqrMagnitude;
                if (sqr >= best) continue;
                best = sqr;
                TargetTrm = clone.transform;
            }
        }

        public float DistanceToTarget()
        {
            return TargetTrm == null ? float.MaxValue : Vector2.Distance(transform.position, TargetTrm.position);
        }

        public bool CanDetectTarget() => IsDetectable(TargetTrm);

        private bool IsDetectable(Transform target)
        {
            return target != null
                   && IsInMyWindow(target.position)
                   && Vector2.Distance(transform.position, target.position) <= data.DetectRange;
        }

        public bool ShouldLoseTarget()
        {
            return TargetTrm == null || !IsInMyWindow(TargetTrm.position);
        }

        #endregion

        #region 공격 / 피격 / 사망
        
        // 소환 직후 시작 체력 배율 (위험도 스케일)
        public void SetHpRate(float rate)
        {
            if (data != null) Hp = MaxHp = Mathf.Max(1f, data.MaxHp * rate);
        }

        public void SetAttackRate(float damageRate, float coolTimeRate)
        {
            _damageRate = damageRate;
            _coolTimeRate = coolTimeRate;
        }

        public virtual bool CanBeDamagedBy(VaccineType type) => true;

        protected virtual SoundType HitSound(bool isCritical) => isCritical ? SoundType.EnemyHitWeak : SoundType.EnemyHit;
        protected virtual SoundType KillSound => SoundType.EnemyKill;

        public virtual bool PerformAttack()
        {
            return TryAttackTarget(data.AttackRange * 1.1f);
        }

        protected bool TryAttackTarget(float range)
        {
            if (TargetTrm == null || !IsInMyWindow(TargetTrm.position)) return false;
            if (DistanceToTarget() > range) return false;

            if (TargetTrm.TryGetComponent(out CloneUnit clone))
            {
                clone.TakeDamage(AttackDamage);
                return true;
            }

            Attacked?.Invoke(this, AttackDamage);
            return true;
        }
        
        public virtual void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            if (IsDead || StateMachine == null) return;

            damage = Status.AbsorbDamage(damage);
            if (damage <= 0f) return;

            Hp -= damage;
            Vector2 dir = (Vector2)transform.position - hitFrom;
            LastHitDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.zero;

            if (Hp <= 0)
            {
                Die(true);
            }
            else
            {
                SoundManager.Play(HitSound(isCritical));
                if (interrupt) StateMachine.ChangeState(EnemyStateType.Hit);
            }

            if (_hitFeedback != null) _hitFeedback.PlayAllFeedback(damage, isCritical);

            Debug.Log($"{Data.EnemyName} HP -{damage}");
        }
        
        protected void Die(bool byPlayer)
        {
            if (IsDead || StateMachine == null) return;

            IsDead = true;
            KilledByPlayer = byPlayer;
            Status.Clear();
            StateMachine.ChangeState(EnemyStateType.Dead);
            if (_deadFeedback != null) _deadFeedback.PlayAllFeedback();
            if (byPlayer) SoundManager.Play(KillSound);
            if (byPlayer && data.DeathSplitChance > 0f && UnityEngine.Random.value < data.DeathSplitChance)
                ProliferateRequested?.Invoke(this);
            Died?.Invoke(this);
        }

        public void SelfDestruct() => Die(false);

        public void Heal(float amount)
        {
            if (IsDead || StateMachine == null || amount <= 0f) return;

            float healed = Mathf.Min(amount, MaxHp - Hp);
            if (healed <= 0f) return;

            Hp += healed;
            if (_healFeedback != null) _healFeedback.PlayAllFeedback(healed);
        }

        public bool IsHurt => !IsDead && Hp < MaxHp;

        public int FindAllies(float radius, List<AbstractEnemy> result)
        {
            result.Clear();
            foreach (var col in Physics2D.OverlapCircleAll(transform.position, radius, 1 << gameObject.layer))
            {
                if (!col.TryGetComponent(out AbstractEnemy ally)) continue;
                if (ally == this || ally.IsDead || ally.StateMachine == null || ally.Range != Range) continue;
                result.Add(ally);
            }
            return result.Count;
        }

        private void CheckProliferate()
        {
            if (_proliferated || IsDead || !data.CanProliferate) return;
            if (Time.time < SpawnTime + data.ProliferateTime) return;

            _proliferated = true;
            ProliferateRequested?.Invoke(this);
        }

        public void SetDespawnHandler(Action<AbstractEnemy> handler)
        {
            _despawnHandler = handler;
        }
        
        public virtual void Despawn()
        {
            StateMachine = null; 

            if (_despawnHandler != null) _despawnHandler.Invoke(this);
            else Destroy(gameObject);
        }

        #endregion

        #region 애니메이션

        public void SetAnimBool(int hash, bool value)
        {
            if (AnimCompo == null || !_animBoolParams.Contains(hash)) return; 
            AnimCompo.SetBool(hash, value);
        }
        
        public void AnimationEndTrigger() => StateMachine?.CurrentState.AnimationEndTrigger();
        public void AnimationActionTrigger() => StateMachine?.CurrentState.AnimationActionTrigger();

        #endregion
        
        private void OnDrawGizmos()
        {
            if (data == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.AttackRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, data.DetectRange);
        }
    }
}
