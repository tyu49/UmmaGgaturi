using System.Collections.Generic;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.Upgrade;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class FirewallWeapon : AbstractWeapon
    {
        [SerializeField] private FirewallWall _wallPrefab;
        [SerializeField] private int _maxCount = 2;
        [SerializeField] private float _duration = 6f;
        [SerializeField] private float _thickness = 12f;
        [SerializeField] private float _minDragLength = 30f;
        [SerializeField] private float _maxLength = 240f;
        [SerializeField] private float _clickLength = 120f;
        [SerializeField, Range(0f, 1f)] private float _burnDamageRatio = 0.5f;
        [SerializeField] private Color _previewColor = new(1f, 0.4f, 0f, 0.35f);

        private readonly List<FirewallWall> _walls = new();
        private PoolManager<FirewallWall> _wallPool;
        private Image _preview;
        private bool _isDrawing;
        private Vector2 _dragStart;
        private BoxCollider2D _drawRange;

        public override VaccineType Type => VaccineType.Firewall;
        public int BaseMaxCount { get; private set; }
        public float BaseDuration { get; private set; }

        public void SetMaxCount(int count) => _maxCount = Mathf.Max(1, count);
        public void SetDuration(float duration) => _duration = Mathf.Max(0.1f, duration);

        protected override void Awake()
        {
            base.Awake();
            BaseMaxCount = _maxCount;
            BaseDuration = _duration;
            _preview = CreateImage("FirewallPreview", transform, _previewColor);
            _preview.enabled = false;
        }

        private void OnDisable() => CancelDrawing();

        private void CancelDrawing()
        {
            _isDrawing = false;
            if (_preview != null) _preview.enabled = false;
        }

        public override void TryAttack(int attackPower) { }

        public override void OnAttackPressed(int attackPower)
        {
            _walls.RemoveAll(w => w == null || !w.IsAlive);
            if (_walls.Count >= _maxCount || _owner == null || _owner.CurRange == null || !EnsurePool()) return;

            _drawRange = _owner.CurRange;
            _dragStart = ClampInDrawRange(Mouse.current.position.ReadValue());
            _isDrawing = true;
        }

        private void Update()
        {
            if (!_isDrawing) return;

            if (_drawRange == null || !_drawRange.gameObject.activeInHierarchy)
            {
                CancelDrawing();
                return;
            }

            SetLine(_preview.rectTransform, _dragStart, GetDragEnd(), _thickness);
            _preview.enabled = true;
        }

        public override void OnAttackReleased(int attackPower)
        {
            if (!_isDrawing) return;
            CancelDrawing();
            if (_drawRange == null) return;

            Vector2 a = _dragStart;
            Vector2 b = GetDragEnd();
            if ((b - a).sqrMagnitude < _minDragLength * _minDragLength)
            {
                Vector2 half = new Vector2(-AimDir.y, AimDir.x) * (_clickLength * 0.5f);
                a = ClampInDrawRange(_dragStart - half);
                b = ClampInDrawRange(_dragStart + half);
            }

            float damage = attackPower * _bonusAttackPower;
            var wall = CreateWall();
            wall.Init(a, b, _thickness, _duration, damage, damage * _burnDamageRatio * UpgradeManager.AttackMultiplier, _whatIsEnemy);
            _walls.Add(wall);
            SoundManager.Play(SoundType.WeaponFirewallDeploy);
        }

        private Vector2 GetDragEnd()
        {
            Vector2 end = ClampInDrawRange(Mouse.current.position.ReadValue());
            return _dragStart + Vector2.ClampMagnitude(end - _dragStart, _maxLength);
        }

        private Vector2 ClampInDrawRange(Vector2 pos)
        {
            return _owner.ClampInRect(AbstractAgent.GetWorldRect(_drawRange), pos);
        }

        private FirewallWall CreateWall()
        {
            Transform range = _drawRange.transform;

            var wall = _wallPool.GetPoolItem();
            wall.transform.SetParent(range.parent != null ? range.parent : range, false);
            wall.transform.SetAsLastSibling();
            wall.SetDespawnHandler(_wallPool.Return);
            return wall;
        }

        private bool EnsurePool()
        {
            if (_wallPool != null) return true;
            if (_wallPrefab == null)
            {
                Debug.LogWarning($"[{name}] FirewallWeapon: 벽 프리팹이 비어있음");
                return false;
            }

            _wallPool = new PoolManager<FirewallWall>(_wallPrefab, _maxCount, PoolContainer.Get(transform, "FirewallWall"));
            return true;
        }
    }
}
