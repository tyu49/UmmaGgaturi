using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Sound;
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
        [SerializeField, Min(1)] private int minBubbleCount = 11;
        [SerializeField, Min(1)] private int maxBubbleCount = 14;
        [SerializeField, Min(1)] private int heartsPerBubble = 6;
        [SerializeField, Min(50f)] private float heartSpeed = 500f;
        [SerializeField, Min(0.1f)] private float warningTime = 3.15f;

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
            // 패링 성공 횟수당 1개 감소 (기본 14~11개, 보스 체력 25% 이하일 때 +4)
            int bonus = boss.BonusProjectileCount;
            int effectiveMinBubbles = minBubbleCount + bonus;
            int effectiveMaxBubbles = maxBubbleCount + bonus;
            int count = Mathf.Clamp(effectiveMaxBubbles - boss.LastParriedCount, effectiveMinBubbles, effectiveMaxBubbles);
            Vector2 bubbleSize = new(effects.ProjectileUnits(172f), effects.ProjectileUnits(56f));
            float marginX = Mathf.Min(bubbleSize.x * 0.54f, area.width * 0.16f);
            float marginY = Mathf.Min(bubbleSize.y * 0.65f, area.height * 0.10f);

            // 11~14개의 말풍선을 격자감 없이 전투 영역 전역에 불규칙하게 소환하되,
            // 다중 후보 샘플링으로 서로 완전히 포개지지 않도록 최소 간격을 유지합니다.
            float xMin = area.xMin + marginX;
            float xMax = area.xMax - marginX;
            float yBandMin = area.yMin + marginY;
            float yBandMax = area.yMax - Mathf.Max(marginY, effects.ScaledUnits(96f));
            Vector2 spacing = new(Mathf.Max(1f, bubbleSize.x * 0.74f), Mathf.Max(1f, bubbleSize.y * 0.88f));

            var placedPositions = new List<Vector2>(count);
            var bubbles = new List<(ILoveYouMessageBubble Bubble, Image Image, Vector2 BasePos, EffectPlayer WarnFx, Transform Owner)>(count);
            for (int i = 0; i < count; i++)
            {
                Vector2 position = PickScatteredPosition(xMin, xMax, yBandMin, yBandMax, spacing, placedPositions);
                placedPositions.Add(position);

                var bubble = Instantiate(bubblePrefab, effects.Parent);
                var rect = (RectTransform)bubble.transform;
                bool rightTail = Random.value < 0.5f;
                bubble.ApplyBubbleVisual(rightTail ? bubblePlayerSprite : bubbleNpcSprite, rightTail, ILoveYouPatternEffects.ProjectileScale);
                ILoveYouPatternEffects.Place(rect, position, bubbleSize);
                bubble.GetComponent<BoxCollider2D>().size = rect.rect.size;
                bubble.Init(boss.Range, null);
                var warnFx = effects.PlayTracked(warningFx, bubble.transform, 0f, effects.ProjectileFx(warningFxScale));
                bubble.AttachTrackedFx(warnFx);
                bubbles.Add((bubble, bubble.GetComponent<Image>(), position, warnFx, bubble.transform));
            }

            SoundManager.Play(SoundType.Warning);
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
                SoundManager.Play(SoundType.BubblePop);

                int effectiveHeartsPerBubble = heartsPerBubble + boss.BonusProjectileCount;
                for (int i = 0; i < effectiveHeartsPerBubble; i++)
                {
                    float angle = (i + 0.5f) * Mathf.PI * 2f / effectiveHeartsPerBubble;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    shots.Add(effects.FireHeart(
                        center,
                        direction,
                        effects.ScaledUnits(heartSpeed * boss.PatternStrength),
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

        private static Vector2 PickScatteredPosition(
            float xMin,
            float xMax,
            float yMin,
            float yMax,
            Vector2 spacing,
            List<Vector2> existing)
        {
            float loX = Mathf.Min(xMin, xMax);
            float hiX = Mathf.Max(xMin, xMax);
            float loY = Mathf.Min(yMin, yMax);
            float hiY = Mathf.Max(yMin, yMax);

            Vector2 bestPos = new(Random.Range(loX, hiX), Random.Range(loY, hiY));
            if (existing.Count == 0)
                return bestPos;

            float bestMinSq = -1f;
            const int attempts = 28;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Vector2 candidate = new(Random.Range(loX, hiX), Random.Range(loY, hiY));
                float nearestSq = float.PositiveInfinity;
                for (int i = 0; i < existing.Count; i++)
                {
                    float dx = (candidate.x - existing[i].x) / spacing.x;
                    float dy = (candidate.y - existing[i].y) / spacing.y;
                    float sq = dx * dx + dy * dy;
                    if (sq < nearestSq)
                        nearestSq = sq;
                }

                // 충분히 떨어진 완전 랜덤 좌표를 찾으면 즉시 채택해 과도한 균등 배치를 피합니다.
                if (nearestSq >= 1f)
                    return candidate;

                if (nearestSq > bestMinSq)
                {
                    bestMinSq = nearestSq;
                    bestPos = candidate;
                }
            }

            return bestPos;
        }
    }
}
