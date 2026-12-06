using System.Collections;
using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    internal sealed class ILoveYouPatternEffects
    {
        private readonly Boss_ILOVEYOU _boss;
        private readonly RectTransform _root;

        public ILoveYouPatternEffects(Boss_ILOVEYOU boss, string name)
        {
            _boss = boss;
            _root = new GameObject(name + " Effects", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            _root.SetParent(boss.transform.parent, false);
            _root.gameObject.layer = boss.gameObject.layer;
            Place(_root, Bounds.center, Bounds.size);
        }

        public Transform Parent => _root;
        public Rect Bounds => AbstractAgent.GetWorldRect(_boss.Range);
        public Vector2 PlayerPosition => _boss.Player.transform.position;
        public float Units(float pixels) => pixels * Mathf.Abs(_boss.Range.transform.lossyScale.x);
        public int Damage => Mathf.Max(1, Mathf.RoundToInt(_boss.AttackDamage * _boss.PatternStrength));

        public Image Show(string name, Vector2 center, Vector2 size, Color color, Sprite sprite = null)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(_root, false);
            image.gameObject.layer = _root.gameObject.layer;
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            Place(image.rectTransform, center, size);
            return image;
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

        public IEnumerator PlayShots(List<Shot> shots)
        {
            while (shots.Count > 0)
            {
                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    var shot = shots[i];
                    var from = shot.Position;
                    shot.Move();
                    bool hit = Crosses(from, shot.Position, PlayerPosition, shot.Radius + Units(9f));
                    if (hit)
                    {
                        HitPlayer(from);
                        if (_boss.Player == null)
                            yield break;
                    }

                    if (!hit && Bounds.Contains(shot.Position) && !shot.Expired)
                        continue;

                    shot.Remove();
                    shots.RemoveAt(i);
                }

                yield return null;
            }
        }

        public Shot Fire(string name, Vector2 origin, Vector2 direction, float speed, float radius, Color color, Sprite sprite)
        {
            var image = Show(name, origin, Vector2.one * (radius * 2f), color, sprite);
            return new Shot(image, direction.normalized * speed, radius);
        }

        public Shot FireHeart(Vector2 origin, Vector2 direction, float speed, float radius, TMP_FontAsset font)
        {
            var image = Show("Heart bullet", origin, Vector2.one * (radius * 2f), Color.clear);
            Label(image, font, "♥", 0f).color = new Color32(255, 61, 122, 255);
            return new Shot(image, direction.normalized * speed, radius);
        }

        public static bool Crosses(Vector2 from, Vector2 to, Vector2 target, float radius)
        {
            Vector2 path = to - from;
            float along = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(target - from, path) / path.sqrMagnitude) : 0f;
            return (target - from - path * along).sqrMagnitude <= radius * radius;
        }

        public void Clear()
        {
            if (_root == null)
                return;

            _root.gameObject.SetActive(false);
            Object.Destroy(_root.gameObject);
        }

        internal sealed class Shot
        {
            private readonly Image _image;
            private readonly float _expiresAt = Time.time + 5f;
            public Vector2 Velocity { get; set; }
            public float Radius { get; }
            public Vector2 Position => _image.transform.position;
            public bool Expired => Time.time >= _expiresAt;

            public Shot(Image image, Vector2 velocity, float radius)
            {
                _image = image;
                Velocity = velocity;
                Radius = radius;
            }

            public void Move() => _image.transform.position += (Vector3)(Velocity * Time.deltaTime);

            public void Reflect(Vector2 target)
            {
                Velocity = (target - Position).normalized * Velocity.magnitude;
                _image.color = new Color32(139, 212, 255, 255);
            }

            public void Remove()
            {
                _image.gameObject.SetActive(false);
                Object.Destroy(_image.gameObject);
            }
        }
    }
}
