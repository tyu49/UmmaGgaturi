using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player.Weapon;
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
        [SerializeField] private LayerMask _whatIsEnemy;
        [SerializeField] private float _canAttackRange;
        [SerializeField] private int _attackPower;
        [SerializeField] private float _attackCool;
        private float _curAttackCool;
        private AbstractWeapon _curWeapon;
        [SerializeField] private List<AbstractWeapon> _weaponPrefabs = new();
        private readonly List<AbstractWeapon> _weaponCompo = new List<AbstractWeapon>();
        [SerializeField] private Transform _weaponParent;
        private readonly Key[] _weaponKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        private void OnEnable()
        {
            transform.position = _moveRange[0].transform.position;
            _curAttackCool = 0;
            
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
            
            if (Mouse.current.leftButton.isPressed)
            {
                TryAttackEnemy();
            }
            
            _curAttackCool += Time.deltaTime;
        }
        

        protected override void Move()
        {
            _mousePos = Mouse.current.position.ReadValue();
            //Tween.Position(transform, _mousePos, _followDur);
            
            Vector2 next = Vector2.Lerp(transform.position, ClampRange(_mousePos), _followDur);
            transform.position = next;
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
        
        // 수정 필요
        private void TryChangeRange(Vector2 dir)
        {
            if (_curRange == null) return;

            Vector2 origin = transform.position;
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, _rangeSearchDistance, _windowLayer);
            Debug.DrawRay(origin, dir * _rangeSearchDistance, Color.red, 0.3f);

            foreach (var hit in hits)
            {
                if (hit.collider != _curRange)
                {
                    _curRange = hit.collider.gameObject.GetComponent<BoxCollider2D>();
                }
            }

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

        private void ChangeWeapon(int index)
        {
            if (_curWeapon == _weaponCompo[index]) return;
            
            _curWeapon.gameObject.SetActive(false);
            _curWeapon = _weaponCompo[index];
            _curWeapon.gameObject.SetActive(true);
        }

        #region 공격 로직 

        // 무기 분리 필요
        private void TryAttackEnemy()
        {
            if (_curWeapon == null) return;
            if (_curAttackCool < _attackCool) return;
            
            _curAttackCool = 0;
            if (!CheckEnemy())
            {
                StartCoroutine(_curWeapon.AttackRoutine());
            }
        }

        private bool CheckEnemy()
        {
            var enemies = Physics2D.OverlapCircleAll(transform.position, _canAttackRange, _whatIsEnemy);
            Debug.Log(enemies);
            if (enemies.Length > 0)
            {
                _curWeapon.AttackEnemy(enemies, _attackPower);
                return true;
            }
            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.orangeRed;
            Gizmos.DrawWireSphere(transform.position, _canAttackRange);
        }

        #endregion
    }
}