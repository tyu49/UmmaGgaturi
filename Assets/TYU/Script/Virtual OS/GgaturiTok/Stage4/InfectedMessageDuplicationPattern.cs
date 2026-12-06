using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class InfectedMessageDuplicationPattern : ILoveYouAttackPattern
    {
        [SerializeField] private ILoveYouMessageBubble bubblePrefab;
        [SerializeField] private Sprite bubbleNpcSprite;
        [SerializeField] private Sprite bubblePlayerSprite;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(1)] private int bubbleCount = 4;
        [SerializeField, Min(1)] private int heartsPerBubble = 6;
        [SerializeField, Min(0.1f)] private float warningTime = 1.15f;

        [Header("Visual Effects")]
        [SerializeField] private EffectPlayer warningFx;
        [SerializeField] private EffectPlayer explodeFx;
        [SerializeField] private EffectPlayer heartTrailFx;
        [SerializeField] private EffectPlayer heartHitFx;
        [SerializeField, Min(0.05f)] private float warningFxScale = 0.55f;
        [SerializeField, Min(0.05f)] private float explodeFxScale = 0.52f;
        [SerializeField, Min(0.05f)] private float heartFxScale = 0.34f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect area = effects.Bounds;
            var bubbles = new List<(ILoveYouMessageBubble Bubble, Image Image, Vector2 BasePos, EffectPlayer WarnFx, Transform Owner)>();
            for (int i = 0; i < bubbleCount; i++)
            {
                var bubble = Instantiate(bubblePrefab, effects.Parent);
                float x = (i + 0.5f) / bubbleCount;
                float marginX = effects.ProjectileUnits(95f);
                var position = new Vector2(Mathf.Lerp(area.xMin + marginX, area.xMax - marginX, x),
                    Mathf.Lerp(area.yMin, area.yMax, Random.Range(0.33f, 0.72f)));
                var rect = (RectTransform)bubble.transform;
                bool rightTail = i % 2 == 1;
                bubble.ApplyBubbleVisual(rightTail ? bubblePlayerSprite : bubbleNpcSprite, rightTail, ILoveYouPatternEffects.ProjectileScale);
                ILoveYouPatternEffects.Place(rect, position, new Vector2(effects.ProjectileUnits(172f), effects.ProjectileUnits(56f)));
                bubble.GetComponent<BoxCollider2D>().size = rect.rect.size;
                bubble.Init(boss.Range, null);
                var warnFx = effects.PlayTracked(warningFx, bubble.transform, 0f, effects.ProjectileFx(warningFxScale));
                bubble.AttachTrackedFx(warnFx);
                bubbles.Add((bubble, bubble.GetComponent<Image>(), position, warnFx, bubble.transform));
            }

            float startedAt = Time.time;
            float explodeAt = startedAt + warningTime;
            while (Time.time < explodeAt)
            {
                float progress = Mathf.Clamp01((Time.time - startedAt) / warningTime);
                float blink = Mathf.PingPong(Time.time * Mathf.Lerp(6f, 16f, progress), 1f);
                Color color = Color.Lerp(new Color32(255, 196, 212, 255), new Color32(255, 92, 134, 255), blink);
                float scalePulse = 1f + blink * (0.06f + progress * 0.08f);
                float jitter = progress * effects.ScaledUnits(3.5f);

                for (int i = 0; i < bubbles.Count; i++)
                {
                    var entry = bubbles[i];
                    if (entry.Bubble == null || entry.Bubble.IsDead)
                    {
                        if (entry.WarnFx != null)
                        {
                            ILoveYouFxPlayer.ReleaseImmediate(entry.WarnFx, entry.Owner);
                            bubbles[i] = (entry.Bubble, entry.Image, entry.BasePos, null, entry.Owner);
                        }
                        continue;
                    }

                    entry.Image.color = color;
                    entry.Bubble.transform.localScale = new Vector3(scalePulse, scalePulse, 1f);
                    entry.Bubble.transform.position = new Vector3(
                        entry.BasePos.x + Random.Range(-jitter, jitter),
                        entry.BasePos.y + Random.Range(-jitter, jitter),
                        entry.Bubble.transform.position.z);
                }

                yield return null;
            }

            var shots = new List<ILoveYouPatternEffects.Shot>();
            foreach (var (bubble, _, _, warnFx, owner) in bubbles)
            {
                if (bubble == null || bubble.IsDead)
                {
                    ILoveYouFxPlayer.ReleaseImmediate(warnFx, owner);
                    continue;
                }

                bubble.ClearAttachedFxImmediate();
                ILoveYouFxPlayer.ReleaseImmediate(warnFx, owner);
                Vector2 center = bubble.transform.position;
                effects.PlayBurst(explodeFx, center, Random.Range(0f, 360f), effects.ProjectileFx(explodeFxScale));

                for (int i = 0; i < heartsPerBubble; i++)
                {
                    float angle = (i + 0.5f) * Mathf.PI * 2f / heartsPerBubble;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    shots.Add(effects.FireHeart(
                        center,
                        direction,
                        effects.ScaledUnits(250f * boss.PatternStrength),
                        effects.ProjectileUnits(13f),
                        font,
                        heartTrailFx,
                        effects.ProjectileFx(heartFxScale),
                        heartHitFx,
                        effects.ProjectileFx(heartFxScale * 0.95f)));
                }

                bubble.gameObject.SetActive(false);
                Destroy(bubble.gameObject);
            }

            yield return effects.PlayShots(shots);
        }
    }
}
