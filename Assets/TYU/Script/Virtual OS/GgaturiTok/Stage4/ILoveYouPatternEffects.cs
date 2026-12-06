using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    internal sealed class ILoveYouPatternEffects
    {
        public const float ProjectileScale = 1.8f;

        private readonly Boss_ILOVEYOU _boss;
        private readonly RectTransform _root;
        private readonly List<(EffectPlayer Fx, Object Owner)> _trackedFx = new();

        public ILoveYouPatternEffects(Boss_ILOVEYOU boss, string name)
        {
            _boss = boss;
            _root = new GameObject(name + " Effects", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            _root.SetParent(boss.transform.parent, false);
            _root.localRotation = Quaternion.identity;
            _root.localScale = Vector3.one;
            _root.gameObject.layer = boss.gameObject.layer;
            Place(_root, Bounds.center, Bounds.size);
        }

        public Transform Parent => _root;
        public Rect Bounds => AbstractAgent.GetWorldRect(_boss.Range);
        public Vector2 PlayerPosition => _boss.Player.transform.position;
        public float Units(float pixels) => pixels * Mathf.Abs(_boss.Range.transform.lossyScale.x);

        /// <summary>
        /// 기준 전투 공간(1500x900) 대비 현재 까투리톡 BattleRange의 크기에 비례한 탄막/말풍선/이펙트 스케일 계수입니다.
        /// </summary>
        public float ArenaScale
        {
            get
            {
                Rect b = Bounds;
                float pxScale = Mathf.Max(Mathf.Abs(_boss.Range.transform.lossyScale.x), 0.0001f);
                float wRatio = (b.width / pxScale) / 1500f;
                float hRatio = (b.height / pxScale) / 900f;
                return Mathf.Clamp(Mathf.Min(wRatio, hRatio), 0.42f, 1.0f);
            }
        }

        public float ScaledUnits(float pixels) => Units(pixels * ArenaScale);
        public float ScaledFx(float fxScale) => fxScale * ArenaScale * Mathf.Abs(_boss.Range.transform.lossyScale.x);
        public float ProjectileUnits(float pixels) => ScaledUnits(pixels * ProjectileScale);
        public float ProjectileFx(float fxScale) => ScaledFx(fxScale * ProjectileScale);
        public int Damage => Mathf.Max(1, Mathf.RoundToInt(_boss.AttackDamage * _boss.PatternStrength));

        public Image Show(string name, Vector2 center, Vector2 size, Color color, Sprite sprite = null)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(_root, false);
            image.gameObject.layer = _root.gameObject.layer;
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
                image.type = Image.Type.Sliced;

            Place(image.rectTransform, center, size);
            return image;
        }

        public static Image AddOverlay(Transform parent, string name, Color color, Material material = null, Sprite sprite = null, float inset = 0f)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.gameObject.layer = parent.gameObject.layer;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            image.color = color;
            image.material = material;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public static void AddFrameBorder(Transform parent, Color color, float thickness = 2.5f)
        {
            CreateEdge(parent, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, color);
            CreateEdge(parent, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color);
            CreateEdge(parent, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color);
            CreateEdge(parent, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, color);
        }

        private static void CreateEdge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.gameObject.layer = parent.gameObject.layer;
            var rect = img.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            img.color = color;
            img.raycastTarget = false;
        }

        public EffectPlayer PlayBurst(EffectPlayer prefab, Vector2 uiPos, float angle = 0f, float scale = 0.5f)
        {
            return ILoveYouFxPlayer.Play(prefab, uiPos, angle, scale);
        }

        public EffectPlayer PlayTracked(EffectPlayer prefab, Transform follow, float angle = 0f, float scale = 0.5f, Vector2 offset = default, float life = 0f)
        {
            if (prefab == null || follow == null)
                return null;

            var fx = ILoveYouFxPlayer.Play(prefab, follow.position, angle, scale, follow, offset, life, follow);
            if (fx != null)
                _trackedFx.Add((fx, follow));
            return fx;
        }

        public static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            var parent = rect.parent;
            float x = Mathf.Max(Mathf.Abs(parent.lossyScale.x), 0.0001f);
            float y = Mathf.Max(Mathf.Abs(parent.lossyScale.y), 0.0001f);
            rect.sizeDelta = new Vector2(size.x / x, size.y / y);
            rect.position = new Vector3(center.x, center.y, parent.position.z);
        }

        public static TMP_Text Label(Image image, TMP_FontAsset font, string text, float horizontalPadding = 6f)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(image.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(horizontalPadding, 0f);
            label.rectTransform.offsetMax = new Vector2(-horizontalPadding, 0f);
            label.font = font;
            label.text = text;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = 24f;
            label.raycastTarget = false;
            return label;
        }

        public void HitPlayer(Vector2 from) => _boss.Player.TakeDamage(Damage, from, _boss.Data);

        /// <summary>
        /// 선분(from -> to)이 활성 분신(CloneUnit)과 충돌하면 데미지를 주고,
        /// 보스 공격으로 분신이 파괴된 경우 그 위치에 핑크색 적군 분신을 생성합니다.
        /// </summary>
        public bool TryHitClone(Vector2 from, Vector2 to, float radius, out Vector2 hitPosition, float damageOverride = -1f)
        {
            hitPosition = to;
            if (CloneUnit.Actives.Count == 0)
                return false;

            float dmg = damageOverride > 0f ? damageOverride : Damage;
            float hitPad = ScaledUnits(18f);
            for (int i = CloneUnit.Actives.Count - 1; i >= 0; i--)
            {
                var clone = CloneUnit.Actives[i];
                if (clone == null || !clone.IsAlive)
                    continue;

                Vector2 clonePos = clone.transform.position;
                if (!Crosses(from, to, clonePos, radius + hitPad))
                    continue;

                hitPosition = clonePos;
                DamageClone(clone, dmg);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 사각형 영역(말풍선·장판) 안에 있는 모든 분신에게 데미지를 적용합니다.
        /// hitSet을 전달하면 동일 공격 내에서 이미 맞은 분신 중복 타격을 방지합니다.
        /// </summary>
        public int HitClonesInRect(Rect area, HashSet<CloneUnit> hitSet = null, float damageOverride = -1f)
        {
            if (CloneUnit.Actives.Count == 0)
                return 0;

            float dmg = damageOverride > 0f ? damageOverride : Damage;
            int hits = 0;
            for (int i = CloneUnit.Actives.Count - 1; i >= 0; i--)
            {
                var clone = CloneUnit.Actives[i];
                if (clone == null || !clone.IsAlive)
                    continue;
                if (hitSet != null && hitSet.Contains(clone))
                    continue;
                if (!area.Contains(clone.transform.position))
                    continue;

                hitSet?.Add(clone);
                DamageClone(clone, dmg);
                hits++;
            }

            return hits;
        }

        public void DamageClone(CloneUnit clone, float damage)
        {
            if (clone == null || !clone.IsAlive || damage <= 0f)
                return;

            Vector2 pos = clone.transform.position;
            float maxHp = clone.MaxHp;
            clone.TakeDamage(damage);
            if (!clone.IsAlive)
                _boss.SpawnCorruptedClone(pos, maxHp);
        }

        public IEnumerator PlayShots(List<Shot> shots)
        {
            while (shots.Count > 0)
            {
                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    var shot = shots[i];
                    var from = shot.Position;
                    shot.Move();
                    bool hit = Crosses(from, shot.Position, PlayerPosition, shot.Radius + ScaledUnits(9f));
                    if (hit)
                    {
                        HitPlayer(from);
                        if (_boss.Player == null)
                            yield break;
                    }
                    else if (TryHitClone(from, shot.Position, shot.Radius, out _))
                    {
                        hit = true;
                    }

                    if (!hit && Bounds.Contains(shot.Position) && !shot.Expired)
                        continue;

                    shot.Remove(playHitFx: hit);
                    shots.RemoveAt(i);
                }

                yield return null;
            }
        }

        public Shot Fire(
            string name,
            Vector2 origin,
            Vector2 direction,
            float speed,
            float radius,
            Color color,
            Sprite sprite,
            EffectPlayer trailFx = null,
            float trailScale = 0.45f,
            EffectPlayer hitFx = null,
            float hitScale = 0.45f,
            bool rotateToVelocity = false)
        {
            var image = Show(name, origin, Vector2.one * (radius * 2f), color, sprite);
            image.preserveAspect = true;
            var velocity = direction.normalized * speed;
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            if (rotateToVelocity)
                image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

            var fx = PlayTracked(trailFx, image.transform, angle, trailScale);
            return new Shot(this, image, velocity, radius, fx, trailScale, hitFx, hitScale, rotateToVelocity);
        }

        public Shot FireHeart(
            Vector2 origin,
            Vector2 direction,
            float speed,
            float radius,
            TMP_FontAsset font,
            EffectPlayer trailFx = null,
            float trailScale = 0.42f,
            EffectPlayer hitFx = null,
            float hitScale = 0.4f)
        {
            var image = Show("Heart bullet", origin, Vector2.one * (radius * 2.2f), Color.clear);
            float maxFont = Mathf.Clamp(24f * ProjectileScale, 24f, 64f);
            var shadow = Label(image, font, "♥", 0f);
            shadow.fontSizeMax = maxFont;
            shadow.color = new Color32(105, 8, 42, 235);
            shadow.rectTransform.anchoredPosition = new Vector2(2f, -2f);

            var label = Label(image, font, "♥", 0f);
            label.fontSizeMax = maxFont;
            label.color = new Color32(255, 24, 96, 255);

            var velocity = direction.normalized * speed;
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            var fx = PlayTracked(trailFx, image.transform, angle, trailScale);
            return new Shot(this, image, velocity, radius, fx, trailScale, hitFx, hitScale, rotateToVelocity: false);
        }

        public static bool Crosses(Vector2 from, Vector2 to, Vector2 target, float radius)
        {
            Vector2 path = to - from;
            float along = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(target - from, path) / path.sqrMagnitude) : 0f;
            return (target - from - path * along).sqrMagnitude <= radius * radius;
        }

        public void Clear()
        {
            for (int i = 0; i < _trackedFx.Count; i++)
                ILoveYouFxPlayer.Release(_trackedFx[i].Fx, _trackedFx[i].Owner);
            _trackedFx.Clear();

            if (_root == null)
                return;

            _root.gameObject.SetActive(false);
            Object.Destroy(_root.gameObject);
        }

        internal sealed class Shot
        {
            private readonly ILoveYouPatternEffects _owner;
            private readonly Image _image;
            private readonly float _expiresAt = Time.time + 5f;
            private readonly float _trailScale;
            private readonly EffectPlayer _hitFx;
            private readonly float _hitScale;
            private readonly bool _rotateToVelocity;
            private EffectPlayer _trailFx;

            public Vector2 Velocity { get; set; }
            public float Radius { get; }
            public Vector2 Position => _image.transform.position;
            public bool Expired => Time.time >= _expiresAt;

            public Shot(
                ILoveYouPatternEffects owner,
                Image image,
                Vector2 velocity,
                float radius,
                EffectPlayer trailFx = null,
                float trailScale = 0.45f,
                EffectPlayer hitFx = null,
                float hitScale = 0.45f,
                bool rotateToVelocity = false)
            {
                _owner = owner;
                _image = image;
                Velocity = velocity;
                Radius = radius;
                _trailFx = trailFx;
                _trailScale = trailScale;
                _hitFx = hitFx;
                _hitScale = hitScale;
                _rotateToVelocity = rotateToVelocity;
            }

            public void Move()
            {
                _image.transform.position += (Vector3)(Velocity * Time.deltaTime);
                if (Velocity.sqrMagnitude > 0.001f)
                {
                    float angle = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                    if (_rotateToVelocity)
                        _image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    ILoveYouFxPlayer.SetAngle(_trailFx, _image.transform, angle);
                }
            }

            public void Reflect(Vector2 target, Vector2 impactPosition, EffectPlayer reflectedTrailFx = null, EffectPlayer parryImpactFx = null, float parryImpactScale = 0.65f)
            {
                var position = _image.transform.position;
                _image.transform.position = new Vector3(impactPosition.x, impactPosition.y, position.z);
                Velocity = (target - impactPosition).normalized * Velocity.magnitude;
                _image.color = new Color32(139, 224, 255, 255);

                float angle = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                if (_rotateToVelocity)
                    _image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

                ILoveYouFxPlayer.Release(_trailFx, _image.transform);
                _trailFx = null;

                if (parryImpactFx != null)
                    _owner.PlayBurst(parryImpactFx, impactPosition, angle, parryImpactScale);

                if (reflectedTrailFx != null)
                    _trailFx = _owner.PlayTracked(reflectedTrailFx, _image.transform, angle, _trailScale);
            }

            public void Remove(bool playHitFx = false, EffectPlayer overrideImpactFx = null, float overrideImpactScale = 0f)
            {
                Vector2 pos = _image != null ? (Vector2)_image.transform.position : Vector2.zero;
                if (_trailFx != null && _image != null)
                {
                    ILoveYouFxPlayer.Release(_trailFx, _image.transform);
                    _trailFx = null;
                }

                if (playHitFx)
                {
                    var fx = overrideImpactFx != null ? overrideImpactFx : _hitFx;
                    float scale = overrideImpactScale > 0f ? overrideImpactScale : _hitScale;
                    if (fx != null)
                        _owner.PlayBurst(fx, pos, Random.Range(0f, 360f), scale);
                }

                if (_image != null)
                {
                    _image.gameObject.SetActive(false);
                    Object.Destroy(_image.gameObject);
                }
            }
        }
    }
}
