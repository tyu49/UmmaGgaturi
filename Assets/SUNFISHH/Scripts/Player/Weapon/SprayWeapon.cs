using System.Collections;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public class SprayWeapon : AbstractWeapon
    {
        [SerializeField] private Image _attackVisual;
        [SerializeField] private float _attackVisualDur;

        [Header("Effect")]
        [SerializeField] private GameObject _effectPrefab;
        [SerializeField] private Shader _effectShader;
        [SerializeField] private float _effectSize = 280f;
        [SerializeField] private float _effectViewSize = 8f;
        private WeaponEffect _effect;

        public override VaccineType Type => VaccineType.Scanner;
        protected override SoundType DefaultAttackSound => SoundType.WeaponSpray;

        protected override void Awake()
        {
            base.Awake();
            if (_effectPrefab != null && _effectShader != null)
                _effect = WeaponEffect.Create(_effectPrefab, _effectShader, transform, _effectViewSize);
        }

        private void OnEnable()
        {
            _attackVisual.enabled = false;
        }

        protected override void AttackEnemy(Collider2D[] enemies, int attackPower)
        {
            foreach (var item in enemies)
            {
                if (item.TryGetComponent(out AbstractEnemy enemy))
                    DealDamage(enemy, attackPower * _bonusAttackPower, transform.position, Type);
            }
        }

        protected override IEnumerator AttackRoutine()
        {
            if (_effect != null)
            {
                SetWorldSize((RectTransform)_effect.transform, Vector2.one * _effectSize);
                _effect.Play();
                yield break;
            }

            _attackVisual.enabled = true;
            yield return new WaitForSeconds(_attackVisualDur);
            _attackVisual.enabled = false;
        }
    }
}
