using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Status;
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
        [SerializeField] private LayerMask _windowLayer;
        [SerializeField] private float _rangeSearchDistance;

        [Header("Attack")] 
        [SerializeField] private int _attackPower;
        private AbstractWeapon _curWeapon;
        [SerializeField] private List<AbstractWeapon> _weaponPrefabs = new();
        private readonly List<AbstractWeapon> _weaponCompo = new List<AbstractWeapon>();
        [SerializeField] private Transform _weaponParent;
        private readonly Key[] _weaponKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        [Header("Hit")]
        [SerializeField] private float _knockbackDistance = 40f;
        [SerializeField] private float _knockbackDuration = 0.12f;
        [SerializeField] private FeedbackPlayer _hitFeedback;

        private StabilityModule _stability;
        public StabilityModule Stability => _stability;
        public bool IsDead => _stability != null && _stability.IsDead;

        private StatusEffectModule _status;
        public StatusEffectModule Status => _status;

        public event Action Defeated;

        protected override void Awake()
        {
            base.Awake();
            if (!TryGetComponent(out moveCompo)) moveCompo = gameObject.AddComponent<AgentMover>();
            if (!TryGetComponent(out _stability)) _stability = gameObject.AddComponent<StabilityModule>();
            if (!TryGetComponent(out _status)) _status = gameObject.AddComponent<StatusEffectModule>();
            _stability.OnDead += HandleDead;
            _status.OnBurnTick += HandleBurnTick;
            if (_hitFeedback == null) _hitFeedback = GetComponentInChildren<FeedbackPlayer>();
        }

        private void OnDestroy()
        {
            if (_stability != null) _stability.OnDead -= HandleDead;
            if (_status != null) _status.OnBurnTick -= HandleBurnTick;
        }

        private void OnEnable()
        {
            transform.position = _moveRange[0].transform.position;
            _curRange = _moveRange[0];

            foreach (var item in _weaponPrefabs)
            {
                var obj = Instantiate(item, _weaponParent);
                _weaponCompo.Add(obj);
                obj.gameObject.SetActive(false);
            }
            
            _curWeapon = _weaponCompo[0];
            _curWeapon.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (IsDead || Time.timeScale <= 0f) return;

            if (_status.IsStunned)
            {
                if (moveCompo.IsKnockback) base.Move();
                return;
            }

            Move();
            KeyBoardValue();

            for (int i = 0; i < _weaponKeys.Length; i++)
            {
                if (Keyboard.current[_weaponKeys[i]].wasPressedThisFrame)
                {
                    ChangeWeapon(i);
                    Debug.Log($"Weapon Changed: {i}");
                    return;
                }
            }
            
            if (Mouse.current.leftButton.isPressed && _curWeapon != null)
            {
                _curWeapon.TryAttack(_attackPower);
            }
        }
        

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
        
        // 현재 창 기준 dir 방향(±60도)에서 가장 가까운 창으로 이동
        private void TryChangeRange(Vector2 dir)
        {
            if (_curRange == null) return;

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

            if (next == null) return;

            _curRange = next;
            moveCompo.StopKnockback();
            moveCompo.SetPosition(ClampInRect(GetWorldRect(next), transform.position));
        }

        private void KeyBoardValue()
        {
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
            TakeDamage(damage, enemy.transform.position);
        }

        public void TakeDamage(int damage, Vector2 hitFrom)
        {
            if (!ApplyDamage(damage)) return;

            Vector2 dir = (Vector2)transform.position - hitFrom;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
            Vector2 to = (Vector2)transform.position + dir * _knockbackDistance;
            if (_curRange != null) to = ClampInRect(GetWorldRect(_curRange), to);
            moveCompo.Knockback(to, _knockbackDuration);

            if (_hitFeedback != null) _hitFeedback.PlayAllFeedback(damage);
        }

        // 보호막 흡수 후 안정성 감소
        private bool ApplyDamage(float damage)
        {
            if (IsDead || _stability.IsInvincible) return false;

            int remain = Mathf.CeilToInt(_status.AbsorbDamage(damage));
            return _stability.TakeDamage(remain);
        }

        private void HandleBurnTick(float damage)
        {
            if (ApplyDamage(damage) && _hitFeedback != null) _hitFeedback.PlayAllFeedback(damage);
        }

        private void HandleDead()
        {
            _status.Clear();
            moveCompo.StopKnockback();
            if (_hitFeedback != null) _hitFeedback.StopAllFeedback();
            if (_curWeapon != null) _curWeapon.gameObject.SetActive(false);
            Defeated?.Invoke();
        }

        #endregion

        private void ChangeWeapon(int index)
        {
            if (index >= _weaponCompo.Count || _curWeapon == _weaponCompo[index]) return;
            
            _curWeapon.gameObject.SetActive(false);
            _curWeapon = _weaponCompo[index];
            _curWeapon.gameObject.SetActive(true);
        }
    }
}