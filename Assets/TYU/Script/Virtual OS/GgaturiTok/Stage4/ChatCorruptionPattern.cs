using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ChatCorruptionPattern : ILoveYouAttackPattern
    {
        [SerializeField] private Material noiseMaterial;
        [SerializeField, Min(1)] private int zoneCount = 3;
        [SerializeField, Min(0.1f)] private float warningTime = 0.9f;
        [SerializeField, Min(0.1f)] private float activeTime = 2.8f;
        [SerializeField, Min(0.1f)] private float damageInterval = 0.55f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;
            Vector2 size = new Vector2(arena.width * 0.23f, arena.height * 0.34f) * boss.PatternStrength;
            var zones = new List<(Rect Area, Image Surface)>();
            for (int i = 0; i < zoneCount; i++)
            {
                float x = (i + 0.5f) / zoneCount;
                var center = new Vector2(Mathf.Lerp(arena.xMin + size.x * 0.5f, arena.xMax - size.x * 0.5f, x),
                    Mathf.Lerp(arena.yMin + size.y * 0.5f, arena.yMax - size.y * 0.5f, Random.Range(0.12f, 0.88f)));
                var image = effects.Show("Corruption zone", center, size, new Color(0.44f, 0.12f, 0.23f, 0.22f));
                var noise = effects.Show("Corruption noise", center, size, Color.white);
                noise.material = noiseMaterial;
                zones.Add((new Rect(center - size * 0.5f, size), image));
            }

            yield return new WaitForSeconds(warningTime);
            foreach (var (_, surface) in zones)
                surface.color = new Color(0.85f, 0.10f, 0.23f, 0.68f);

            float endsAt = Time.time + activeTime;
            float nextDamage = Time.time;
            while (Time.time < endsAt)
            {
                if (Time.time >= nextDamage)
                {
                    foreach (var (zone, _) in zones)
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

                yield return null;
            }
        }
    }
}
