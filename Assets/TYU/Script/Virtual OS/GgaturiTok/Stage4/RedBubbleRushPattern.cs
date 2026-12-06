using System.Collections;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class RedBubbleRushPattern : ILoveYouAttackPattern
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(0.1f)] private float warningTime = 0.85f;
        [SerializeField, Min(0.1f)] private float rushTime = 0.43f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;
            int edge = Random.Range(0, 3);
            bool vertical = edge == 2;
            float laneWidth = Mathf.Min(vertical ? arena.width : arena.height, effects.Units(150f * boss.PatternStrength));
            float halfLane = laneWidth * 0.5f;
            Vector2 player = effects.PlayerPosition;
            float lane = vertical ? Mathf.Clamp(player.x, arena.xMin + halfLane, arena.xMax - halfLane)
                                  : Mathf.Clamp(player.y, arena.yMin + halfLane, arena.yMax - halfLane);
            Vector2 laneSize = vertical ? new Vector2(laneWidth, arena.height) : new Vector2(arena.width, laneWidth);
            Vector2 laneCenter = vertical ? new Vector2(lane, arena.center.y) : new Vector2(arena.center.x, lane);
            var warning = effects.Show("Rush warning lane", laneCenter, laneSize, new Color(0.95f, 0.12f, 0.24f, 0.32f));

            var size = vertical ? new Vector2(laneWidth, effects.Units(64f)) : new Vector2(effects.Units(175f), laneWidth);
            var start = vertical ? new Vector2(lane, arena.yMax + size.y * 0.5f)
                                 : new Vector2(edge == 0 ? arena.xMin - size.x * 0.5f : arena.xMax + size.x * 0.5f, lane);
            var end = vertical ? new Vector2(lane, arena.yMin - size.y * 0.5f)
                               : new Vector2(edge == 0 ? arena.xMax + size.x * 0.5f : arena.xMin - size.x * 0.5f, lane);
            var bubble = effects.Show("Red rushing message", Vector2.MoveTowards(start, end, vertical ? size.y : size.x), size,
                new Color32(188, 22, 54, 255));
            ILoveYouPatternEffects.Label(bubble, font, "사랑해!");
            yield return new WaitForSeconds(warningTime);

            warning.gameObject.SetActive(false);
            float duration = rushTime / boss.PatternStrength;
            Vector2 previous = start;
            bool hit = false;
            for (float elapsed = 0f; elapsed < duration;)
            {
                elapsed += Time.deltaTime;
                Vector2 position = Vector2.Lerp(start, end, elapsed / duration);
                ILoveYouPatternEffects.Place(bubble.rectTransform, position, size);
                var swept = Rect.MinMaxRect(Mathf.Min(position.x, previous.x) - size.x * 0.5f, Mathf.Min(position.y, previous.y) - size.y * 0.5f,
                    Mathf.Max(position.x, previous.x) + size.x * 0.5f, Mathf.Max(position.y, previous.y) + size.y * 0.5f);
                if (!hit && swept.Contains(effects.PlayerPosition))
                {
                    hit = true;
                    effects.HitPlayer(position);
                    if (boss.Player == null)
                        yield break;
                }

                previous = position;
                yield return null;
            }
        }
    }
}
