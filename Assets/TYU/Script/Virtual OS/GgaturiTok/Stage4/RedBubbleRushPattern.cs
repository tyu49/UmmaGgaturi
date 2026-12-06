using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class RedBubbleRushPattern : ILoveYouAttackPattern
    {
        private const int RushCount = 3;

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite bubbleNpcSprite;
        [SerializeField] private Sprite bubblePlayerSprite;
        [SerializeField] private Material warningNoiseMaterial;
        [SerializeField, Min(0.1f)] private float warningTime = 0.85f;
        [SerializeField, Min(0.1f)] private float rushTime = 0.43f;

        [Header("Visual Effects")]
        [SerializeField] private EffectPlayer warningFx;
        [SerializeField] private EffectPlayer rushTrailFx;
        [SerializeField] private EffectPlayer hitImpactFx;
        [SerializeField, Min(0.05f)] private float warningFxScale = 0.55f;
        [SerializeField, Min(0.05f)] private float rushTrailScale = 0.65f;
        [SerializeField, Min(0.05f)] private float hitFxScale = 0.65f;

        private sealed class RushUnit
        {
            public Image Warning;
            public Image Bubble;
            public EffectPlayer WarnFx;
            public Vector2 Size;
            public Vector2 Start;
            public Vector2 End;
            public Vector2 Previous;
            public Vector2 Dir;
            public float Angle;
            public bool Hit;
            public HashSet<CloneUnit> HitClones;
        }

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;
            Vector2 player = effects.PlayerPosition;

            // 까투리톡 전투 공간 비율(ArenaScale)과 탄막 배율(1.8x)에 맞춘 돌진 말풍선 크기
            Vector2 horizontalSize = new(effects.ProjectileUnits(174f), effects.ProjectileUnits(62f));
            Vector2 verticalSize = new(effects.ProjectileUnits(212f), effects.ProjectileUnits(64f));

            int rushCount = RushCount + boss.BonusProjectileCount;
            var units = new List<RushUnit>(rushCount);
            var usedVerticalX = new List<float>();
            var usedHorizontalY = new List<float>();

            for (int i = 0; i < rushCount; i++)
            {
                bool aimPlayer = i == 0;
                int edge = Random.Range(0, 3); // 0: 좌->우, 1: 우->좌, 2: 위->아래 (3개 모두 개별 랜덤 방향)
                bool vertical = edge == 2;
                Vector2 size = vertical ? verticalSize : horizontalSize;
                float laneWidth = vertical ? size.x : size.y;
                float halfLane = laneWidth * 0.5f;

                float lane;
                if (vertical)
                {
                    float minX = arena.xMin + halfLane;
                    float maxX = arena.xMax - halfLane;
                    lane = aimPlayer
                        ? Mathf.Clamp(player.x, minX, maxX)
                        : PickSpacedCoord(minX, maxX, laneWidth * 0.85f, usedVerticalX);
                    usedVerticalX.Add(lane);
                }
                else
                {
                    float minY = arena.yMin + halfLane;
                    float maxY = arena.yMax - halfLane;
                    lane = aimPlayer
                        ? Mathf.Clamp(player.y, minY, maxY)
                        : PickSpacedCoord(minY, maxY, laneWidth * 1.15f, usedHorizontalY);
                    usedHorizontalY.Add(lane);
                }

                Vector2 laneSize = vertical ? new Vector2(laneWidth, arena.height) : new Vector2(arena.width, laneWidth);
                Vector2 laneCenter = vertical ? new Vector2(lane, arena.center.y) : new Vector2(arena.center.x, lane);

                var warning = effects.Show("Rush warning lane", laneCenter, laneSize, new Color(0.95f, 0.12f, 0.24f, 0.24f));
                if (warningNoiseMaterial != null)
                    ILoveYouPatternEffects.AddOverlay(warning.transform, "WarningNoise", new Color(1f, 0.24f, 0.36f, 0.72f), warningNoiseMaterial);
                ILoveYouPatternEffects.AddFrameBorder(warning.transform, new Color(1f, 0.22f, 0.34f, 0.85f), 2f);

                Vector2 start = vertical
                    ? new Vector2(lane, arena.yMax + size.y * 0.5f)
                    : new Vector2(edge == 0 ? arena.xMin - size.x * 0.5f : arena.xMax + size.x * 0.5f, lane);
                Vector2 end = vertical
                    ? new Vector2(lane, arena.yMin - size.y * 0.5f)
                    : new Vector2(edge == 0 ? arena.xMax + size.x * 0.5f : arena.xMin - size.x * 0.5f, lane);
                Vector2 previewPos = Vector2.MoveTowards(start, end, vertical ? size.y : size.x);

                bool rightTail = edge == 1;
                Sprite chosenBubble = rightTail ? bubblePlayerSprite : bubbleNpcSprite;
                var bubble = effects.Show("Red rushing message", previewPos, size, new Color32(255, 102, 132, 255), chosenBubble);
                if (chosenBubble != null && chosenBubble.border != Vector4.zero)
                    bubble.pixelsPerUnitMultiplier = 0.5f;

                if (warningNoiseMaterial != null)
                {
                    var noise = ILoveYouPatternEffects.AddOverlay(bubble.transform, "GlitchOverlay", new Color(1f, 0.22f, 0.36f, 0.65f), warningNoiseMaterial, chosenBubble);
                    if (chosenBubble != null && chosenBubble.border != Vector4.zero)
                    {
                        noise.type = Image.Type.Sliced;
                        noise.pixelsPerUnitMultiplier = 0.5f;
                    }
                }

                var label = ILoveYouPatternEffects.Label(bubble, font, "사랑해!");
                label.color = new Color32(72, 6, 24, 255);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontSizeMin = 16f;
                label.fontSizeMax = 42f;
                label.rectTransform.offsetMin = new Vector2(rightTail ? 16f : 30f, 10f);
                label.rectTransform.offsetMax = new Vector2(rightTail ? -30f : -16f, -10f);

                var warnFx = effects.PlayTracked(warningFx, bubble.transform, 0f, effects.ProjectileFx(warningFxScale));
                Vector2 rushDir = (end - start).normalized;
                float rushAngle = Mathf.Atan2(rushDir.y, rushDir.x) * Mathf.Rad2Deg;

                units.Add(new RushUnit
                {
                    Warning = warning,
                    Bubble = bubble,
                    WarnFx = warnFx,
                    Size = size,
                    Start = start,
                    End = end,
                    Previous = start,
                    Dir = rushDir,
                    Angle = rushAngle,
                    Hit = false,
                    HitClones = new HashSet<CloneUnit>()
                });
            }

            SoundManager.Play(SoundType.Warning);
            float warnEnd = Time.time + warningTime;
            while (Time.time < warnEnd)
            {
                float blink = Mathf.PingPong(Time.time * 12f, 1f);
                float alpha = Mathf.Lerp(0.14f, 0.36f, blink);
                float pulse = 1f + blink * 0.045f;
                for (int i = 0; i < units.Count; i++)
                {
                    units[i].Warning.color = new Color(0.95f, 0.12f, 0.24f, alpha);
                    units[i].Bubble.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
                yield return null;
            }

            SoundManager.Play(SoundType.BubbleRush);
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                ILoveYouFxPlayer.ReleaseImmediate(u.WarnFx, u.Bubble.transform);
                u.Warning.gameObject.SetActive(false);
                u.Bubble.rectTransform.localScale = Vector3.one;
                // 트레일이 글씨 중앙을 덮지 않도록 말풍선 뒤쪽(진행 반대 방향)으로 오프셋 배치
                Vector2 trailOffset = -u.Dir * (Mathf.Abs(u.Dir.x) > 0.5f ? u.Size.x * 0.42f : u.Size.y * 0.42f);
                effects.PlayTracked(rushTrailFx, u.Bubble.transform, u.Angle, effects.ProjectileFx(rushTrailScale), trailOffset);
            }

            float duration = rushTime / boss.PatternStrength;
            for (float elapsed = 0f; elapsed < duration;)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    Vector2 position = Vector2.Lerp(u.Start, u.End, t);
                    ILoveYouPatternEffects.Place(u.Bubble.rectTransform, position, u.Size);
                    var swept = Rect.MinMaxRect(
                        Mathf.Min(position.x, u.Previous.x) - u.Size.x * 0.5f,
                        Mathf.Min(position.y, u.Previous.y) - u.Size.y * 0.5f,
                        Mathf.Max(position.x, u.Previous.x) + u.Size.x * 0.5f,
                        Mathf.Max(position.y, u.Previous.y) + u.Size.y * 0.5f);
                    if (!u.Hit && swept.Contains(effects.PlayerPosition))
                    {
                        u.Hit = true;
                        effects.PlayBurst(hitImpactFx, effects.PlayerPosition, u.Angle, effects.ProjectileFx(hitFxScale));
                        effects.HitPlayer(position);
                        if (boss.Player == null)
                            yield break;
                    }

                    if (effects.HitClonesInRect(swept, u.HitClones) > 0)
                        effects.PlayBurst(hitImpactFx, position, u.Angle, effects.ProjectileFx(hitFxScale));

                    u.Previous = position;
                }

                yield return null;
            }
        }

        private static float PickSpacedCoord(float min, float max, float minGap, List<float> existing)
        {
            if (max <= min)
                return min;

            float best = Random.Range(min, max);
            float bestDist = -1f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float candidate = Random.Range(min, max);
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < existing.Count; i++)
                    nearest = Mathf.Min(nearest, Mathf.Abs(candidate - existing[i]));

                if (nearest >= minGap)
                    return candidate;

                if (nearest > bestDist)
                {
                    bestDist = nearest;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
