using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Status;
using SUNFISHH.Scripts.Upgrade;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SUNFISHH.Scripts.Player
{
    public class PlayerAgent : AbstractAgent
    {
        [Header("Settings")] 
        [SerializeField] private float _followDur = 0.3f;
        private Vector2 _mousePos;
        
        [Header("Change Range")]
        [SerializeField] private List<BoxCollider2D> _moveRange;
        private BoxCollider2D _curRange;
        public BoxCollider2D CurRange => _curRange;
        [SerializeField] private LayerMask _windowLayer;
        [SerializeField] private float _rangeSearchDistance;

        [Header("Attack")] 
        [SerializeField] private int _attackPower;
        private AbstractWeapon _curWeapon;
        [SerializeField] private List<AbstractWeapon> _weaponPrefabs = new();
        private readonly List<AbstractWeapon> _weaponCompo = new List<AbstractWeapon>();
        [SerializeField] private Transform _weaponParent;
        private readonly Key[] _weaponKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        [Header("Dash")]
        [SerializeField] private float _dashDistance = 140f;
        [SerializeField] private float _dashDuration = 0.16f;
        [SerializeField] private float _dashCool = 1f;
        [SerializeField] private float _dashStunRadius = 120f;
        [SerializeField] private float _dashStunTime = 1f;
        [SerializeField] private LayerMask _whatIsEnemy = 1 << 12;
        private float _availableDashTime;
        public bool IsDashing { get; private set; }

        [Header("Right Click")]
        [SerializeField] private bool _rightClickDash = true; // false면 우클릭을 대시 대신 이벤트로 넘김
        public bool RightClickDash { get => _rightClickDash; set => _rightClickDash = value; }
        public event Action RightClickPressed;
        public event Action RightClickReleased;

        [Header("Hit")]
        [SerializeField] private float _knockbackDistance = 40f;
        [SerializeField] private float _knockbackDuration = 0.12f;
        [SerializeField] private FeedbackPlayer _hitFeedback;
        [SerializeField] private FeedbackPlayer _healFeedback;
        private BlinkFeedback _blink;

        [Header("Sound")]
        [SerializeField, Range(0f, 1f)] private float _dangerRatio = 0.15f;
        private readonly HashSet<StatusType> _debuffs = new();

        private StabilityModule _stability;
        public StabilityModule Stability => _stability;
        public bool IsDead => _stability != null && _stability.IsDead;

        private StatusEffectModule _status;
        public StatusEffectModule Status => _status;

        public event Action Defeated;
        public bool InputLocked { get; set; }

        private int _windowMoveLock;
        public bool WindowMoveLocked => _windowMoveLock > 0;
        public void LockWindowMove() => _windowMoveLock++;
        public void UnlockWindowMove() => _windowMoveLock = Mathf.Max(0, _windowMoveLock - 1);

        protected override void Awake()
        {
            base.Awake();
            _moveRange.RemoveAll(range => range == null);
            if (_moveRange.Count == 0) Debug.LogError($"{name}: _moveRange 비어있음", this);
            if (!TryGetComponent(out moveCompo)) moveCompo = gameObject.AddComponent<AgentMover>();
            if (!TryGetComponent(out _stability)) _stability = gameObject.AddComponent<StabilityModule>();
            if (!TryGetComponent(out _status)) _status = gameObject.AddComponent<StatusEffectModule>();
            _stability.OnDead += HandleDead;
            _stability.OnHealed += HandleHealed;
            _stability.OnStabilityChanged += HandleStabilityChanged;
            _status.OnBurnTick += HandleBurnTick;
            _status.OnApplied += HandleStatusApplied;
            _status.OnRemoved += HandleStatusRemoved;
            if (_healFeedback == null)
            {
                var heal = transform.Find("HealFeedback");
                if (heal != null) _healFeedback = heal.GetComponent<FeedbackPlayer>();
            }
            if (_hitFeedback == null) _hitFeedback = GetComponentInChildren<FeedbackPlayer>();
            if (_hitFeedback != null) _hitFeedback.TryGetComponent(out _blink);

            foreach (var item in _weaponPrefabs)
            {
                var obj = Instantiate(item, _weaponParent);
                _weaponCompo.Add(obj);
                obj.gameObject.SetActive(false);
            }

            Cursor.visible = false;
        }

        private void OnDestroy()
        {
            if (_stability != null)
            {
                _stability.OnDead -= HandleDead;
                _stability.OnHealed -= HandleHealed;
                _stability.OnStabilityChanged -= HandleStabilityChanged;
            }
            if (_status != null)
            {
                _status.OnBurnTick -= HandleBurnTick;
                _status.OnApplied -= HandleStatusApplied;
                _status.OnRemoved -= HandleStatusRemoved;
            }
        }

        private void OnEnable()
        {
            transform.position = _moveRange[0].transform.position;
            _curRange = _moveRange[0];

            if (_curWeapon != null) _curWeapon.gameObject.SetActive(false);
            _curWeapon = _weaponCompo[0];
            _curWeapon.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (IsDead || InputLocked || Time.timeScale <= 0f) return;

            var maxRange = AbstractWindow.MaxRange;
            if (maxRange != null && _curRange != maxRange) ChangeRange(maxRange);

            if (_status.IsStunned)
            {
                if (moveCompo.IsKnockback) base.Move();
                return;
            }

            if (IsDashing)
            {
                UpdateDash();
                return;
            }

            Move();
            KeyBoardValue();

            if (IsDashPressed())
            {
                TryDash();
                return;
            }

            if (!_rightClickDash) HandleRightClick();

            for (int i = 0; i < _weaponKeys.Length; i++)
            {
                if (Keyboard.current[_weaponKeys[i]].wasPressedThisFrame)
                {
                    ChangeWeapon(i);
                    Debug.Log($"Weapon Changed: {i}");
                    return;
                }
            }

            if (_curWeapon == null) return;

            var mouse = Mouse.current;
            if (mouse.leftButton.wasPressedThisFrame) _curWeapon.OnAttackPressed(_attackPower);
            if (mouse.leftButton.isPressed) _curWeapon.TryAttack(_attackPower);
            if (mouse.leftButton.wasReleasedThisFrame) _curWeapon.OnAttackReleased(_attackPower);
        }

        #region 대시

        private bool IsDashPressed()
        {
            return (_rightClickDash && Mouse.current.rightButton.wasPressedThisFrame)
                   || Keyboard.current.shiftKey.wasPressedThisFrame;
        }

        private void HandleRightClick()
        {
            var mouse = Mouse.current;
            if (mouse.rightButton.wasPressedThisFrame) RightClickPressed?.Invoke();
            if (mouse.rightButton.wasReleasedThisFrame) RightClickReleased?.Invoke();
        }

        private void TryDash()
        {
            if (Time.time < _availableDashTime || _curRange == null) return;
            _availableDashTime = Time.time + _dashCool;

            Vector2 pos = transform.position;
            Vector2 dir = _curWeapon != null ? _curWeapon.AimDir : Vector2.right;
            Vector2 to = ClampInRect(GetWorldRect(_curRange), pos + dir * _dashDistance);

            IsDashing = true;
            SoundManager.Play(SoundType.Dash);
            _stability.SetInvincible(_dashDuration);
            moveCompo.Knockback(to, _dashDuration);
        }

        private void UpdateDash()
        {
            base.Move();
            if (moveCompo.IsKnockback) return;

            IsDashing = false;
            StunAround();
        }
        
        private void StunAround()
        {
            foreach (var col in Physics2D.OverlapCircleAll(transform.position, _dashStunRadius, _whatIsEnemy))
            {
                if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead) continue;
                if (!enemy.IsInMyWindow(transform.position)) continue;
                enemy.Status.Apply(StatusType.Stun, _dashStunTime);
            }
        }

        #endregion
        

        protected override void Move()
        {
            if (moveCompo.IsKnockback)
            {
                base.Move();
                return;
            }

            _mousePos = Mouse.current.position.ReadValue();
            //Tween.Position(transform, _mousePos, _followDur);

            moveCompo.Follow(ClampRange(_mousePos), _followDur * _status.SpeedMultiplier);
        }
        
        
        protected Vector2 ClampRange(Vector2 nextPos)
        {
            Vector2 pos = nextPos;
            
            foreach (var range in _moveRange)
            {
                if (range.OverlapPoint(pos))
                {
                    if(_curRange != null)
                    {
                        if (_curRange != range)
                        {
                            // 현재 범위가 아니면
                            continue;
                        }
                    }
                    _curRange = range;
                    return pos;
                }
                
            }
            
            Bounds bounds = _curRange.bounds;

            float left = bounds.min.x + _rangeOffset.x;
            float right = bounds.max.x - _rangeOffset.x;
            float bottom = bounds.min.y + _rangeOffset.y;
            float top = bounds.max.y - _rangeOffset.y;

            pos.x = left <= right ? Mathf.Clamp(pos.x, left, right) : bounds.center.x;
            pos.y = bottom <= top ? Mathf.Clamp(pos.y, bottom, top) : bounds.center.y;

            return pos;
        }       
        
        private void TryChangeRange(Vector2 dir)
        {
            if (_curRange == null || AbstractWindow.MaxRange != null) return;

            Vector2 origin = GetWorldRect(_curRange).center;
            BoxCollider2D next = null;
            float best = float.MaxValue;

            foreach (var col in Physics2D.OverlapCircleAll(origin, _rangeSearchDistance, _windowLayer))
            {
                if (col == _curRange || col is not BoxCollider2D box) continue;

                Vector2 toCenter = GetWorldRect(box).center - origin;
                if (toCenter.sqrMagnitude < 0.0001f || Vector2.Dot(toCenter.normalized, dir) < 0.5f) continue;

                if (toCenter.sqrMagnitude < best)
                {
                    best = toCenter.sqrMagnitude;
                    next = box;
                }
            }

            if (next != null) ChangeRange(next);
        }

        private void ChangeRange(BoxCollider2D next)
        {
            _curRange = next;
            moveCompo.StopKnockback();
            Vector2 center = GetWorldRect(next).center;
            moveCompo.SetPosition(center);
            Mouse.current?.WarpCursorPosition(RectTransformUtility.WorldToScreenPoint(null, center));

            var window = next.GetComponentInParent<AbstractWindow>();
            if (window != null) window.BringToFront();
        }

        private void KeyBoardValue()
        {
            if (WindowMoveLocked) return;
            if (Keyboard.current.wKey.wasPressedThisFrame)
            {
                TryChangeRange(Vector2.up);
            }

            if (Keyboard.current.aKey.wasPressedThisFrame)
            {
                TryChangeRange(Vector2.left);
            }

            if (Keyboard.current.sKey.wasPressedThisFrame)
            {
                TryChangeRange(Vector2.down);
            }

            if (Keyboard.current.dKey.wasPressedThisFrame)
            {
                TryChangeRange(Vector2.right);
            }
        }

        #region 전투 관련

        public void OnEnemyAttacked(AbstractEnemy enemy, int damage)
        {
            TakeDamage(damage, enemy.transform.position, enemy.Data);
        }
        
        public void TakeDamage(int damage, Vector2 hitFrom, EnemyDataSO source)
        {
            if (source != null && damage > 0)
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * SignatureAnalyzer.TakenMultiplierOf(source)));
            TakeDamage(damage, hitFrom);
        }

        public void TakeDamage(int damage, Vector2 hitFrom)
        {
            if (!ApplyDamage(damage)) return;

            Push(hitFrom, _knockbackDistance, _knockbackDuration);
            SoundManager.Play(SoundType.PlayerHit);

            if (_hitFeedback != null) _hitFeedback.PlayAllFeedback(damage);
        }
        
        public void Push(Vector2 from, float distance, float duration)
        {
            if (IsDead || IsDashing) return;

            Vector2 dir = (Vector2)transform.position - from;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
            Vector2 to = (Vector2)transform.position + dir * distance;
            if (_curRange != null) to = ClampInRect(GetWorldRect(_curRange), to);
            moveCompo.Knockback(to, duration);
        }
        
        private bool ApplyDamage(float damage)
        {
            if (IsDead || _stability.IsInvincible) return false;

            int remain = Mathf.CeilToInt(_status.AbsorbDamage(damage));
            return _stability.TakeDamage(remain);
        }

        private void HandleBurnTick(float damage)
        {
            if (!ApplyDamage(damage)) return;
            SoundManager.Play(SoundType.PlayerHit);
            if (_hitFeedback != null) _hitFeedback.PlayAllFeedback(damage);
        }

        private void HandleHealed(int amount)
        {
            SoundManager.Play(SoundType.Heal);
            if (_healFeedback != null) _healFeedback.PlayAllFeedback(amount);
        }

        private void HandleStabilityChanged(int cur, int max)
        {
            if (!IsDead && cur < max * _dangerRatio) SoundManager.PlayLoop(SoundType.Danger);
            else SoundManager.StopLoop();
        }

        // 보호막은 디버프 아님
        private void HandleStatusApplied(StatusType type)
        {
            if (type != StatusType.Shield && _debuffs.Add(type)) SoundManager.Play(SoundType.Debuff);
        }

        private void HandleStatusRemoved(StatusType type)
        {
            if (_debuffs.Remove(type) && !IsDead) SoundManager.Play(SoundType.DebuffClear);
        }

        private void HandleDead()
        {
            SoundManager.StopLoop();
            SoundManager.Play(SoundType.PlayerDead);
            _status.Clear();
            IsDashing = false;
            moveCompo.StopKnockback();
            if (_hitFeedback != null) _hitFeedback.StopAllFeedback();
            if (_curWeapon != null) _curWeapon.gameObject.SetActive(false);
            Defeated?.Invoke();
        }

        #endregion

        public T GetWeapon<T>() where T : AbstractWeapon
        {
            foreach (var weapon in _weaponCompo)
                if (weapon is T found) return found;
            return null;
        }

        private void ChangeWeapon(int index)
        {
            if (index >= _weaponCompo.Count || _curWeapon == _weaponCompo[index]) return;
            
            _curWeapon.gameObject.SetActive(false);
            _curWeapon = _weaponCompo[index];
            _curWeapon.gameObject.SetActive(true);
            if (_blink != null) _blink.Blink(_curWeapon.ChangeColor);
        }
    }
}