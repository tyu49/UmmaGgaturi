using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Sound;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ChatCorruptionPattern : ILoveYouAttackPattern
    {
        [SerializeField] private Material noiseMaterial;
        [SerializeField, Min(1)] private int zoneCount = 3;
        [SerializeField, Min(0.1f)] private float warningTime = 0.9f;
        [SerializeField, Min(0.1f)] private float activeTime = 2.8f;
        [SerializeField, Min(0.1f)] private float damageInterval = 0.55f;

        [Header("Visual Effects")]
        [SerializeField] private EffectPlayer zoneWarningFx;
        [SerializeField] private EffectPlayer zoneActiveFx;
        [SerializeField] private EffectPlayer zoneActivateBurstFx;
        [SerializeField, Min(0.05f)] private float zoneFxScale = 1.0f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;

            // 단순 빨간 사각형 범위를 제거하고 정사각(1:1) 파티클 이펙트 자체가 곧 실제 피격 영역이 되도록 구성
            float side = Mathf.Min(arena.width * 0.25f, arena.height * 0.36f) * boss.PatternStrength;
            Vector2 size = new(side, side);

            float ppu = Mathf.Max(1f, UIEffectCamera.PixelsPerUnit);
            float uniformZoneScale = Mathf.Max(0.45f, ((side / ppu) / 1.72f) * zoneFxScale);

            var zones = new List<(Rect Area, Transform Anchor, EffectPlayer WarnFx)>();
            for (int i = 0; i < zoneCount; i++)
            {
                float x = (i + 0.5f) / zoneCount;
                var center = new Vector2(
                    Mathf.Lerp(arena.xMin + side * 0.5f, arena.xMax - side * 0.5f, x),
                    Mathf.Lerp(arena.yMin + side * 0.5f, arena.yMax - side * 0.5f, Random.Range(0.14f, 0.86f)));

                // 단순 빨간 사각형 UI를 그리지 않고 투명 앵커만 배치해 파티클이 영역을 직접 표현합니다.
                var anchor = effects.Show("Corruption zone anchor", center, size, Color.clear).transform;
                var warnFx = effects.PlayTracked(zoneWarningFx, anchor, 0f, uniformZoneScale * 0.92f);
                zones.Add((new Rect(center - size * 0.5f, size), anchor, warnFx));
            }

            SoundManager.Play(SoundType.GlitchShort);
            yield return new WaitForSeconds(warningTime);

            SoundManager.Play(SoundType.CorruptionActivate);
            foreach (var (area, anchor, warnFx) in zones)
            {
                ILoveYouFxPlayer.ReleaseImmediate(warnFx, anchor);
                effects.PlayBurst(zoneActivateBurstFx, area.center, Random.Range(0f, 360f), uniformZoneScale * 0.95f);
                effects.PlayTracked(zoneActiveFx, anchor, 0f, uniformZoneScale);
            }

            float endsAt = Time.time + activeTime;
            float nextDamage = Time.time;
            float nextCloneDamage = Time.time;
            while (Time.time < endsAt)
            {
                if (boss.Player == null)
                    yield break;

                if (Time.time >= nextDamage)
                {
                    foreach (var (zone, _, _) in zones)
                    {
                        if (!zone.Contains(effects.PlayerPosition))
                            continue;

                        effects.HitPlayer(zone.center);
                        if (boss.Player == null)
                            yield break;

                        nextDamage = Time.time + damageInterval;
                        break;
                    }
                }

                if (Time.time >= nextCloneDamage)
                {
                    int cloneHits = 0;
                    foreach (var (zone, _, _) in zones)
                        cloneHits += effects.HitClonesInRect(zone);

                    if (cloneHits > 0)
                        nextCloneDamage = Time.time + damageInterval;
                }

                yield return null;
            }
        }
    }
}
