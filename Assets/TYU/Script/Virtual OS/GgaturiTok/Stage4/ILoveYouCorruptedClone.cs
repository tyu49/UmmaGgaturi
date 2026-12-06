using System.Collections.Generic;
using System.Reflection;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    /// <summary>
    /// ILOVEYOU 보스의 공격으로 파괴된 플레이어 분신이 타락해 생성되는 핑크색 적군 분신입니다.
    /// AbstractEnemy(Enemy 레이어 12)를 상속해 플레이어의 무기로 다시 공격·처치할 수 있으며,
    /// 살아 있는 동안 플레이어를 향해 핑크색 탄막을 발사합니다.
    /// </summary>
    public sealed class ILoveYouCorruptedClone : AbstractEnemy
    {
        private const int EnemyLayer = 12;
        private const int MaxActiveCorruptedClones = 6;

        private static readonly FieldInfo EnemyDataField =
            typeof(AbstractEnemy).GetField("data", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo EnemyNameField =
            typeof(EnemyDataSO).GetField("<EnemyName>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DisplayNameField =
            typeof(EnemyDataSO).GetField("<DisplayName>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MaxHpField =
            typeof(EnemyDataSO).GetField("<MaxHp>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo AttackDamageField =
            typeof(EnemyDataSO).GetField("<AttackDamage>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo AttackCoolTimeField =
            typeof(EnemyDataSO).GetField("<AttackCoolTime>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DeadDestroyDelayField =
            typeof(EnemyDataSO).GetField("<DeadDestroyDelay>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo XpField =
            typeof(EnemyDataSO).GetField("<Xp>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Color32 PinkBodyColor = new(255, 86, 152, 245);
        private static readonly Color32 PinkBorderColor = new(255, 186, 220, 255);
        private static readonly Color32 PinkHpBgColor = new(56, 12, 34, 225);
        private static readonly Color32 PinkHpFillColor = new(255, 58, 134, 255);
        private static readonly Color32 PinkShotColor = new(255, 72, 148, 255);
        private static readonly Color32 PinkShotCoreColor = new(255, 224, 238, 255);

        public static readonly List<ILoveYouCorruptedClone> Actives = new();

        private readonly List<EnemyShot> _shots = new();
        private Boss_ILOVEYOU _boss;
        private PlayerAgent _player;
        private EnemyDataSO _runtimeData;
        private RectTransform _hpFill;
        private Image _bodyImage;
        private float _nextShotAt;
        private float _attackInterval = 0.85f;
        private float _shotSpeed = 420f;
        private float _shotRadius = 9f;
        private float _shotLife = 2.4f;
        private int _shotDamage = 8;

        private sealed class EnemyShot
        {
            public RectTransform Rect;
            public Vector2 Velocity;
            public float Radius;
            public float ExpiresAt;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Actives.Clear();

        public static ILoveYouCorruptedClone Spawn(
            Boss_ILOVEYOU boss,
            Vector2 worldPosition,
            float maxHp,
            Sprite cursorSprite = null)
        {
            if (boss == null || boss.IsDead || boss.Range == null || boss.Player == null || boss.transform.parent == null)
                return null;

            // 동시 존재 상한 초과 시 가장 오래된 감염 분신을 정리해 화면 도배를 방지합니다.
            Actives.RemoveAll(c => c == null || c.IsDead);
            while (Actives.Count >= MaxActiveCorruptedClones)
            {
                var oldest = Actives[0];
                Actives.RemoveAt(0);
                if (oldest != null)
                    oldest.ForceDespawn();
            }

            Transform parent = boss.transform.parent;
            var go = new GameObject("Infected Clone", typeof(RectTransform), typeof(Image), typeof(BoxCollider2D));
            go.SetActive(false);
            go.layer = EnemyLayer;
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(44f, 44f);
            rect.localScale = Vector3.one * Mathf.Clamp(boss.ArenaScale, 0.72f, 1.0f);
            rect.position = new Vector3(worldPosition.x, worldPosition.y, parent.position.z);

            var col = go.GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(44f, 44f);

            var bodyImg = go.GetComponent<Image>();
            bodyImg.raycastTarget = false;
            bodyImg.sprite = cursorSprite;
            bodyImg.preserveAspect = cursorSprite != null;
            bodyImg.color = PinkBodyColor;

            // 보스와 비슷한 핑크색 외곽 프레임과 상단 핑크 HP바를 구성합니다.
            ILoveYouPatternEffects.AddFrameBorder(go.transform, PinkBorderColor, 2.5f);
            var hpFill = BuildHpBar(go.transform);

            var clone = go.AddComponent<ILoveYouCorruptedClone>();
            clone._boss = boss;
            clone._player = boss.Player;
            clone._bodyImage = bodyImg;
            clone._hpFill = hpFill;
            clone._shotDamage = Mathf.Max(1, Mathf.RoundToInt(boss.AttackDamage * 0.65f));
            clone._runtimeData = CreateRuntimeData(Mathf.Max(25, Mathf.RoundToInt(maxHp)), clone._shotDamage, clone._attackInterval);
            EnemyDataField?.SetValue(clone, clone._runtimeData);

            go.SetActive(true);
            clone.Init(boss.Range, boss.Player.transform);
            clone._nextShotAt = Time.time + 0.45f;
            clone.RefreshHpBar();
            return clone;
        }

        public static void ClearAll()
        {
            for (int i = Actives.Count - 1; i >= 0; i--)
            {
                var c = Actives[i];
                if (c != null)
                    c.ForceDespawn();
            }
            Actives.Clear();
        }

        private void OnEnable()
        {
            if (!Actives.Contains(this))
                Actives.Add(this);
        }

        private void OnDisable()
        {
            Actives.Remove(this);
            ClearShots();
        }

        private void OnDestroy()
        {
            Actives.Remove(this);
            ClearShots();
            if (_runtimeData != null)
            {
                Destroy(_runtimeData);
                _runtimeData = null;
            }
        }

        protected override void SetUpStates(EnemyStateMachine machine)
        {
            base.SetUpStates(machine);
            machine.AddState(EnemyStateType.Idle, new TurretState(this, machine));
            machine.AddState(EnemyStateType.Chase, new TurretState(this, machine));
        }

        public override void TakeDamage(float damage, Vector2 hitFrom, bool interrupt = true, bool isCritical = false)
        {
            base.TakeDamage(damage, hitFrom, interrupt: false, isCritical: isCritical);
            RefreshHpBar();
            if (IsDead)
            {
                ClearShots();
                ForceDespawn();
            }
        }

        private void TickTurret()
        {
            if (IsDead || _boss == null || _boss.IsDead || _player == null || _player.IsDead || Range == null)
            {
                ForceDespawn();
                return;
            }

            float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.05f;
            float baseScale = Mathf.Clamp(_boss.ArenaScale, 0.72f, 1.0f);
            transform.localScale = Vector3.one * (baseScale * pulse);

            if (Time.time >= _nextShotAt)
            {
                _nextShotAt = Time.time + _attackInterval;
                FireAtPlayer();
            }

            UpdateShots();
        }

        private void FireAtPlayer()
        {
            if (_player == null || Range == null || transform.parent == null)
                return;

            Vector2 origin = transform.position;
            Vector2 target = _player.transform.position;
            Vector2 dir = (target - origin).normalized;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.down;

            float unitScale = Mathf.Max(0.45f, _boss.ArenaScale) * Mathf.Max(Mathf.Abs(Range.transform.lossyScale.x), 0.0001f);
            float radius = _shotRadius * unitScale;
            float speed = _shotSpeed * unitScale;

            var shotGo = new GameObject("Infected Clone Shot", typeof(RectTransform), typeof(Image));
            shotGo.layer = gameObject.layer;
            shotGo.transform.SetParent(transform.parent, false);
            var img = shotGo.GetComponent<Image>();
            img.color = PinkShotColor;
            img.raycastTarget = false;

            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            ILoveYouPatternEffects.Place(rt, origin, Vector2.one * (radius * 2.2f));
            ILoveYouPatternEffects.AddOverlay(shotGo.transform, "Core", PinkShotCoreColor, inset: 3f);

            _shots.Add(new EnemyShot
            {
                Rect = rt,
                Velocity = dir * speed,
                Radius = radius,
                ExpiresAt = Time.time + _shotLife
            });
            SoundManager.Play(SoundType.EnemyShot);
        }

        private void UpdateShots()
        {
            if (_shots.Count == 0 || Range == null)
                return;

            Rect bounds = AbstractAgent.GetWorldRect(Range);
            Vector2 playerPos = _player != null ? (Vector2)_player.transform.position : Vector2.zero;
            float playerHitPad = 9f * Mathf.Max(0.45f, _boss.ArenaScale) * Mathf.Max(Mathf.Abs(Range.transform.lossyScale.x), 0.0001f);

            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                var s = _shots[i];
                if (s.Rect == null)
                {
                    _shots.RemoveAt(i);
                    continue;
                }

                Vector2 from = s.Rect.position;
                Vector2 to = from + s.Velocity * Time.deltaTime;
                s.Rect.position = new Vector3(to.x, to.y, s.Rect.position.z);

                bool hit = _player != null && !_player.IsDead
                    && ILoveYouPatternEffects.Crosses(from, to, playerPos, s.Radius + playerHitPad);
                if (hit)
                    _player.TakeDamage(_shotDamage, from, _boss != null ? _boss.Data : null);

                if (hit || Time.time >= s.ExpiresAt || !bounds.Contains(to))
                {
                    s.Rect.gameObject.SetActive(false);
                    Destroy(s.Rect.gameObject);
                    _shots.RemoveAt(i);
                }
            }
        }

        private void ClearShots()
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                var s = _shots[i];
                if (s.Rect != null)
                {
                    s.Rect.gameObject.SetActive(false);
                    Destroy(s.Rect.gameObject);
                }
            }
            _shots.Clear();
        }

        private void RefreshHpBar()
        {
            if (_hpFill == null)
                return;

            float ratio = MaxHp > 0f ? Mathf.Clamp01(Hp / MaxHp) : 0f;
            _hpFill.anchorMax = new Vector2(ratio, 1f);
        }

        public void ForceDespawn()
        {
            ClearShots();
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private static RectTransform BuildHpBar(Transform parent)
        {
            var bgGo = new GameObject("HpBar", typeof(RectTransform), typeof(Image));
            bgGo.layer = parent.gameObject.layer;
            bgGo.transform.SetParent(parent, false);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = PinkHpBgColor;
            bgImg.raycastTarget = false;

            var bgRt = bgImg.rectTransform;
            bgRt.anchorMin = new Vector2(0.5f, 0.5f);
            bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(0f, 30f);
            bgRt.sizeDelta = new Vector2(44f, 6f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.layer = parent.gameObject.layer;
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = PinkHpFillColor;
            fillImg.raycastTarget = false;

            var fillRt = fillImg.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            return fillRt;
        }

        private static EnemyDataSO CreateRuntimeData(int maxHp, int damage, float coolTime)
        {
            var so = ScriptableObject.CreateInstance<EnemyDataSO>();
            so.name = "ILOVEYOU_InfectedClone_RuntimeData";
            EnemyNameField?.SetValue(so, "Infected Clone");
            DisplayNameField?.SetValue(so, "감염된 분신");
            MaxHpField?.SetValue(so, maxHp);
            AttackDamageField?.SetValue(so, damage);
            AttackCoolTimeField?.SetValue(so, coolTime);
            DeadDestroyDelayField?.SetValue(so, 0.05f);
            XpField?.SetValue(so, 0);
            return so;
        }

        private sealed class TurretState : EnemyState
        {
            private readonly ILoveYouCorruptedClone _clone;

            public TurretState(ILoveYouCorruptedClone clone, EnemyStateMachine machine) : base(clone, machine, "Idle")
            {
                _clone = clone;
            }

            public override void UpdateState() => _clone.TickTurret();
        }
    }
}
