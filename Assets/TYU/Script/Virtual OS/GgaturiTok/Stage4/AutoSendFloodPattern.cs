using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class AutoSendFloodPattern : ILoveYouAttackPattern
    {
        [SerializeField] private ILoveYouMessageBubble bubblePrefab;
        [SerializeField] private Sprite bubbleNpcSprite;
        [SerializeField] private Sprite bubblePlayerSprite;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Material previewNoiseMaterial;
        [SerializeField, Min(1)] private int minWaveCount = 2;
        [SerializeField, Min(1)] private int maxWaveCount = 7;
        [SerializeField, Min(0.02f)] private float initialCharInterval = 0.075f;
        [SerializeField, Min(0.1f)] private float waveInterval = 0.46f;
        [SerializeField, Min(1f)] private float bubbleSpeed = 525f;

        [Header("Visual Effects")]
        [SerializeField] private EffectPlayer sendBurstFx;
        [SerializeField] private EffectPlayer spawnBurstFx;
        [SerializeField, Min(0.05f)] private float burstFxScale = 0.42f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;
            var active = new List<(ILoveYouMessageBubble Bubble, float Direction, float Speed)>();

            // 패링 성공 횟수당 1회 감소 (기본 최대 7회~최소 2회, 보스 체력 25% 이하일 때 최대치 +4)
            int bonus = boss.BonusProjectileCount;
            int effectiveMaxWaves = maxWaveCount + bonus;
            int totalWaves = Mathf.Clamp(effectiveMaxWaves - boss.LastParriedCount, minWaveCount, effectiveMaxWaves);

            float inputHeight = effects.ScaledUnits(40f);
            Vector2 previewCenter = new Vector2(arena.center.x, arena.yMin + inputHeight * 0.5f + effects.ScaledUnits(4f));
            var preview = effects.Show("Auto-send preview", previewCenter, new Vector2(arena.width * 0.82f, inputHeight),
                new Color32(46, 12, 34, 245));
            if (previewNoiseMaterial != null)
                ILoveYouPatternEffects.AddOverlay(preview.transform, "InputNoise", new Color(1f, 0.25f, 0.48f, 0.55f), previewNoiseMaterial);
            ILoveYouPatternEffects.AddFrameBorder(preview.transform, new Color(1f, 0.32f, 0.58f, 0.95f), 2.5f);
            var previewText = ILoveYouPatternEffects.Label(preview, font, "");
            previewText.color = new Color32(255, 230, 242, 255);

            const string message = "사랑해";
            int lastTyped = 0;
            for (int i = 1; i <= message.Length; i++)
            {
                previewText.text = message.Substring(0, i) + "_";
                lastTyped = i;
                SoundManager.Play(SoundType.TypingTick);
                yield return new WaitForSeconds(initialCharInterval);
            }

            Vector2 size = new Vector2(effects.ProjectileUnits(172f), effects.ProjectileUnits(56f));
            float baseSpeed = effects.ScaledUnits(bubbleSpeed) * boss.PatternStrength;
            float nextWaveAt = Time.time;
            float clearTextAt = float.PositiveInfinity;
            float hideInputAt = float.PositiveInfinity;
            int sent = 0;

            while (sent < totalWaves || active.Count > 0)
            {
                float now = Time.time;

                if (now >= clearTextAt)
                {
                    previewText.text = "";
                    clearTextAt = float.PositiveInfinity;
                }

                if (now >= hideInputAt && preview.gameObject.activeSelf)
                {
                    preview.gameObject.SetActive(false);
                    hideInputAt = float.PositiveInfinity;
                }

                float typingStart = nextWaveAt - waveInterval * 0.72f;
                if (sent > 0 && sent < totalWaves && now >= typingStart && now < nextWaveAt)
                {
                    float progress = Mathf.InverseLerp(typingStart, nextWaveAt, now);
                    int typed = Mathf.Clamp(Mathf.FloorToInt(progress * message.Length) + 1, 1, message.Length);
                    if (typed != lastTyped)
                    {
                        lastTyped = typed;
                        SoundManager.Play(SoundType.TypingTick);
                    }
                    previewText.text = message.Substring(0, typed) + "_";
                }

                if (sent < totalWaves && now >= nextWaveAt)
                {
                    previewText.text = message;
                    effects.PlayBurst(sendBurstFx, previewCenter, 0f, effects.ScaledFx(burstFxScale));
                    SoundManager.Play(SoundType.BubblePop);
                    clearTextAt = now + 0.09f;

                    int maxSpawnInclusive = 3 + boss.BonusProjectileCount;
                    int spawnCount = Random.Range(2, maxSpawnInclusive + 1);
                    var spawnedYs = new List<float>(spawnCount);
                    float yMin = arena.yMin + inputHeight + size.y * 0.75f;
                    float yMax = arena.yMax - size.y * 0.65f;
                    float minYGap = size.y * 1.18f;

                    for (int n = 0; n < spawnCount; n++)
                    {
                        float y = PickRandomY(yMin, yMax, minYGap, spawnedYs);
                        spawnedYs.Add(y);

                        float direction = Random.value < 0.5f ? 1f : -1f;
                        float staggerX = Random.Range(0f, size.x * 0.75f);
                        float x = direction > 0f
                            ? arena.xMin + size.x * 0.5f - staggerX
                            : arena.xMax - size.x * 0.5f + staggerX;

                        var bubble = Instantiate(bubblePrefab, effects.Parent);
                        var rect = (RectTransform)bubble.transform;
                        bool rightTail = direction < 0f;
                        bubble.ApplyBubbleVisual(rightTail ? bubblePlayerSprite : bubbleNpcSprite, rightTail, ILoveYouPatternEffects.ProjectileScale);
                        ILoveYouPatternEffects.Place(rect, new Vector2(x, y), size);
                        bubble.GetComponent<BoxCollider2D>().size = rect.rect.size;
                        bubble.Init(boss.Range, null);

                        float clampedSpawnX = Mathf.Clamp(x, arena.xMin + size.x * 0.35f, arena.xMax - size.x * 0.35f);
                        effects.PlayBurst(spawnBurstFx, new Vector2(clampedSpawnX, y), direction > 0f ? 0f : 180f, effects.ProjectileFx(burstFxScale * 0.72f));

                        float speed = baseSpeed * Random.Range(0.86f, 1.16f);
                        active.Add((bubble, direction, speed));
                    }

                    sent++;
                    lastTyped = 0;
                    if (sent >= totalWaves)
                        hideInputAt = now + 0.12f;
                    else
                        nextWaveAt = now + waveInterval * Random.Range(0.88f, 1.12f);
                }

                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var (bubble, direction, speed) = active[i];
                    if (bubble == null || bubble.IsDead)
                    {
                        active.RemoveAt(i);
                        continue;
                    }

                    Vector2 from = bubble.transform.position;
                    Vector2 to = from + Vector2.right * (direction * speed * Time.deltaTime);
                    bubble.SetPosition(to);
                    var swept = Rect.MinMaxRect(Mathf.Min(from.x, to.x) - size.x * 0.5f, to.y - size.y * 0.5f,
                        Mathf.Max(from.x, to.x) + size.x * 0.5f, to.y + size.y * 0.5f);
                    bool hit = swept.Contains(effects.PlayerPosition);
                    if (hit)
                    {
                        effects.PlayBurst(sendBurstFx, effects.PlayerPosition, 0f, effects.ProjectileFx(burstFxScale));
                        effects.HitPlayer(from);
                        if (boss.Player == null)
                            yield break;
                    }
                    else if (effects.HitClonesInRect(swept) > 0)
                    {
                        effects.PlayBurst(sendBurstFx, to, 0f, effects.ProjectileFx(burstFxScale));
                        hit = true;
                    }

                    if (!hit && (direction > 0f ? swept.xMax < arena.xMax : swept.xMin > arena.xMin))
                        continue;

                    bubble.gameObject.SetActive(false);
                    Destroy(bubble.gameObject);
                    active.RemoveAt(i);
                }

                yield return null;
            }
        }

        private static float PickRandomY(float yMin, float yMax, float minGap, List<float> existing)
        {
            if (yMax <= yMin)
                return yMin;

            float bestY = Random.Range(yMin, yMax);
            float bestMinDist = -1f;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                float candidate = Random.Range(yMin, yMax);
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < existing.Count; i++)
                    nearest = Mathf.Min(nearest, Mathf.Abs(candidate - existing[i]));

                if (nearest >= minGap)
                    return candidate;

                if (nearest > bestMinDist)
                {
                    bestMinDist = nearest;
                    bestY = candidate;
                }
            }

            return bestY;
        }
    }
}
