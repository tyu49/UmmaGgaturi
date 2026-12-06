using System.Collections;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Upgrade;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    public abstract class AbstractWeapon : MonoBehaviour
    {
        public const float WEAKNESS_MULTIPLIER = 2f;
        private const float MIN_AIM_MOVE = 1.5f;

        [SerializeField] protected float _bonusAttackPower;
        [SerializeField] protected LayerMask _whatIsEnemy = 1 << 12;
        [SerializeField] protected float _attackRange = 70f;
        [SerializeField] protected float _attackCool = 0.3f;
        [SerializeField] private Color _changeColor = Color.white;
        [SerializeField] private SoundType _attackSound = SoundType.Attack;
        public Color ChangeColor => _changeColor;
        private float _availableAttackTime;

        protected PlayerAgent _owner;
        private Vector2 _prevPos;

        public abstract VaccineType Type { get; }
        public Vector2 AimDir { get; private set; } = Vector2.right;
        protected virtual SoundType DefaultAttackSound => SoundType.Attack;

        protected virtual void Awake()
        {
            _owner = GetComponentInParent<PlayerAgent>();
            if (_owner == null) _owner = FindAnyObjectByType<PlayerAgent>();
            _prevPos = transform.position;
        }
        
        private void LateUpdate()
        {
            Vector2 pos = transform.position;
            Vector2 moved = pos - _prevPos;
            if (moved.sqrMagnitude > MIN_AIM_MOVE * MIN_AIM_MOVE) AimDir = moved.normalized;
            _prevPos = pos;
        }

        public virtual void TryAttack(int attackPower)
        {
            if (Time.time < _availableAttackTime) return;
            _availableAttackTime = Time.time + _attackCool;

            Attack(attackPower);
            SoundType sfx = _attackSound != SoundType.Attack ? _attackSound : DefaultAttackSound;
            SoundManager.Play(sfx);
            StartCoroutine(AttackRoutine());
        }

        public virtual void OnAttackPressed(int attackPower) { }
        public virtual void OnAttackReleased(int attackPower) { }

        protected virtual void Attack(int attackPower)
        {
            var enemies = Physics2D.OverlapCircleAll(transform.position, _attackRange, _whatIsEnemy);
            if (enemies.Length > 0)
                AttackEnemy(enemies, attackPower);
        }

        protected virtual void AttackEnemy(Collider2D[] enemies, int attackPower) { }

        protected virtual IEnumerator AttackRoutine()
        {
            yield break;
        }

        protected bool TryGetRangeRect(out Rect rect)
        {
            rect = default;
            if (_owner == null || _owner.CurRange == null) return false;
            rect = AbstractAgent.GetWorldRect(_owner.CurRange);
            return true;
        }
        
        public static void DealDamage(AbstractEnemy enemy, float damage, Vector2 hitFrom, VaccineType type, bool interrupt = true)
        {
            if (!enemy.CanBeDamagedBy(type)) return;
            damage *= UpgradeManager.AttackMultiplier * SignatureAnalyzer.DamageMultiplierOf(enemy.Data);
            bool isWeak = type != VaccineType.None && enemy.Data != null && enemy.Data.Weakness == type;
            enemy.TakeDamage(isWeak ? damage * WEAKNESS_MULTIPLIER : damage, hitFrom, interrupt, isWeak);
        }

        #region 런타임 비주얼

        public static Image CreateImage(string objName, Transform parent, Color color)
        {
            var obj = new GameObject(objName, typeof(RectTransform), typeof(Image));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);

            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void SetWorldSize(RectTransform rt, Vector2 worldSize)
        {
            float scale = rt.parent != null ? Mathf.Max(rt.parent.lossyScale.x, 0.0001f) : 1f;
            rt.sizeDelta = worldSize / scale;
        }
        
        public static void SetLine(RectTransform rt, Vector2 from, Vector2 to, float width)
        {
            Vector2 diff = to - from;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.position = new Vector3(from.x, from.y, rt.position.z);
            rt.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            SetWorldSize(rt, new Vector2(diff.magnitude, width));
        }

        #endregion

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.orangeRed;
            Gizmos.DrawWireSphere(transform.position, _attackRange);
        }
    }
}
