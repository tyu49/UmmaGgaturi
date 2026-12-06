using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class InfectedMessageDuplicationPattern : ILoveYouAttackPattern
    {
        [SerializeField] private ILoveYouMessageBubble bubblePrefab;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(1)] private int bubbleCount = 4;
        [SerializeField, Min(1)] private int heartsPerBubble = 6;
        [SerializeField, Min(0.1f)] private float warningTime = 1.15f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect area = effects.Bounds;
            var bubbles = new List<(ILoveYouMessageBubble Bubble, Image Image)>();
            for (int i = 0; i < bubbleCount; i++)
            {
                var bubble = Instantiate(bubblePrefab, effects.Parent);
                float x = (i + 0.5f) / bubbleCount;
                var position = new Vector2(Mathf.Lerp(area.xMin, area.xMax, x), Mathf.Lerp(area.yMin, area.yMax, Random.Range(0.33f, 0.72f)));
                var rect = (RectTransform)bubble.transform;
                ILoveYouPatternEffects.Place(rect, position, new Vector2(effects.Units(155f), effects.Units(45f)));
                bubble.GetComponent<BoxCollider2D>().size = rect.rect.size;
                bubble.Init(boss.Range, null);
                bubbles.Add((bubble, bubble.GetComponent<Image>()));
            }

            float explodeAt = Time.time + warningTime;
            while (Time.time < explodeAt)
            {
                Color color = Color.Lerp(new Color32(111, 28, 70, 255), new Color32(224, 64, 105, 255), Mathf.PingPong(Time.time * 6f, 1f));
                foreach (var (bubble, image) in bubbles)
                    if (bubble != null && !bubble.IsDead)
                        image.color = color;

                yield return null;
            }

            var shots = new List<ILoveYouPatternEffects.Shot>();
            foreach (var (bubble, _) in bubbles)
            {
                if (bubble == null || bubble.IsDead)
                    continue;

                Vector2 center = bubble.transform.position;
                for (int i = 0; i < heartsPerBubble; i++)
                {
                    float angle = (i + 0.5f) * Mathf.PI * 2f / heartsPerBubble;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    shots.Add(effects.FireHeart(center, direction, effects.Units(250f * boss.PatternStrength), effects.Units(13f), font));
                }

                bubble.gameObject.SetActive(false);
                Destroy(bubble.gameObject);
            }

            yield return effects.PlayShots(shots);
        }
    }
}
