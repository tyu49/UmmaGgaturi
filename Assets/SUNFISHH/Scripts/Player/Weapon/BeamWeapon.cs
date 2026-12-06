using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class BeamWeapon : AbstractWeapon
    {
        [SerializeField] private Image _beamVisual;
        [SerializeField] private Color _beamColor = new(0f, 1f, 0.4f, 1f);
        [SerializeField] private float _hitRadius = 16f;
        [SerializeField] private float _visualWidth = 12f;
        [SerializeField] private float _visualDur = 0.22f;
        [SerializeField] private float _maxLength = 1000f;
        [SerializeField] private float _autoAimRange = 600f;

        [Header("Effect")]
        [SerializeField] private EffectPlayer _bodyFx;
        [SerializeField] private EffectPlayer _tipFx;
        [SerializeField] private float _bodyFxLength = 4f; // 몸통 프리팹 원래 길이(유닛)
        [SerializeField] private float _fxWidthScale = 1f;

        private readonly HashSet<AbstractEnemy> _hitEnemies = new();
        private Vector2 _beamStart;
        private Vector2 _beamEnd;

        public override VaccineType Type => VaccineType.Patch;
        protected override SoundType DefaultAttackSound => SoundType.WeaponBeam;

        protected override void Awake()
        {
            base.Awake();
            if (_beamVisual == null) _beamVisual = CreateImage("BeamVisual", transform, _beamColor);
            _beamVisual.enabled = false;
        }

        private void OnEnable()
        {
            if (_beamVisual != null) _beamVisual.enabled = false;
        }

        protected override void Attack(int attackPower)
        {
            _beamStart = transform.position;
            Vector2 dir = GetAutoAimDir(_beamStart);
            float length = LengthToRangeEdge(_beamStart, dir);
            _beamEnd = _beamStart + dir * length;

            _hitEnemies.Clear();
            foreach (var hit in Physics2D.CircleCastAll(_beamStart, _hitRadius, dir, length, _whatIsEnemy))
            {
                if (hit.collider.TryGetComponent(out AbstractEnemy enemy) && _hitEnemies.Add(enemy))
                    DealDamage(enemy, attackPower * _bonusAttackPower, _beamStart, Type);
            }
        }
        
        private Vector2 GetAutoAimDir(Vector2 origin)
        {
            if (!TryGetRangeRect(out Rect rect)) return AimDir;

            Vector2 best = AimDir;
            float bestSqr = float.MaxValue;
            foreach (var col in Physics2D.OverlapCircleAll(origin, _autoAimRange, _whatIsEnemy))
            {
                if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead || !enemy.CanBeDamagedBy(Type)) continue;
                if (!rect.Contains(enemy.transform.position)) continue;

                Vector2 to = (Vector2)enemy.transform.position - origin;
                if (to.sqrMagnitude >= bestSqr || to.sqrMagnitude < 0.01f) continue;
                bestSqr = to.sqrMagnitude;
                best = to.normalized;
            }
            return best;
        }

        private float LengthToRangeEdge(Vector2 origin, Vector2 dir)
        {
            if (!TryGetRangeRect(out Rect r)) return _maxLength;

            float t = _maxLength;
            if (dir.x > 0.0001f) t = Mathf.Min(t, (r.xMax - origin.x) / dir.x);
            else if (dir.x < -0.0001f) t = Mathf.Min(t, (r.xMin - origin.x) / dir.x);
            if (dir.y > 0.0001f) t = Mathf.Min(t, (r.yMax - origin.y) / dir.y);
            else if (dir.y < -0.0001f) t = Mathf.Min(t, (r.yMin - origin.y) / dir.y);
            return Mathf.Max(0f, t);
        }

        protected override IEnumerator AttackRoutine()
        {
            if (_bodyFx != null && UIEffectCamera.CanPlay)
            {
                PlayBeamFx();
                yield break;
            }

            SetLine(_beamVisual.rectTransform, _beamStart, _beamEnd, _visualWidth);
            _beamVisual.enabled = true;

            for (float t = 0f; t < _visualDur; t += Time.deltaTime)
            {
                Color c = _beamColor;
                c.a *= 1f - t / _visualDur;
                _beamVisual.color = c;
                yield return null;
            }

            _beamVisual.enabled = false;
        }
        
        private void PlayBeamFx()
        {
            Vector2 diff = _beamEnd - _beamStart;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            var body = UIEffectCamera.Play(_bodyFx, _beamStart, angle);
            if (body != null)
                body.transform.localScale = new Vector3(diff.magnitude / (UIEffectCamera.PixelsPerUnit * _bodyFxLength), _fxWidthScale, 1f);
            UIEffectCamera.Play(_tipFx, _beamEnd, angle);
        }
    }
}
