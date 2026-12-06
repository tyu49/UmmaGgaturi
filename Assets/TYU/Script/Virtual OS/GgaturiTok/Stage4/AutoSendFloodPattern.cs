using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class AutoSendFloodPattern : ILoveYouAttackPattern
    {
        [SerializeField] private ILoveYouMessageBubble bubblePrefab;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(1)] private int waveCount = 4;
        [SerializeField, Min(0.1f)] private float waveInterval = 0.75f;
        [SerializeField, Min(1f)] private float bubbleSpeed = 350f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            Rect arena = effects.Bounds;
            var active = new List<(ILoveYouMessageBubble Bubble, float Direction)>();
            float inputHeight = effects.Units(38f);
            Vector2 previewCenter = new Vector2(arena.center.x, arena.yMin + inputHeight * 0.5f);
            var preview = effects.Show("Auto-send preview", previewCenter, new Vector2(arena.width * 0.78f, inputHeight),
                new Color32(60, 16, 43, 245));
            var previewText = ILoveYouPatternEffects.Label(preview, font, "");
            string message = "사랑해";
            for (int i = 1; i <= message.Length; i++)
            {
                previewText.text = message.Substring(0, i) + "_";
                yield return new WaitForSeconds(0.18f);
            }

            Vector2 size = new Vector2(effects.Units(155f), effects.Units(45f));
            float speed = effects.Units(bubbleSpeed) * boss.PatternStrength;
            float nextWaveAt = Time.time;
            int sent = 0;
            while (sent < waveCount || active.Count > 0)
            {
                if (sent > 0 && sent < waveCount && Time.time >= nextWaveAt - waveInterval * 0.65f)
                {
                    float progress = Mathf.InverseLerp(nextWaveAt - waveInterval * 0.65f, nextWaveAt, Time.time);
                    int typed = Mathf.Min(message.Length, Mathf.FloorToInt(progress * (message.Length + 1)));
                    previewText.text = message.Substring(0, typed) + "_";
                }

                if (sent < waveCount && Time.time >= nextWaveAt)
                {
                    previewText.text = $"사랑해  >>  전송 {sent + 1}";
                    int gap = Random.Range(0, 4);
                    for (int lane = 0; lane < 4; lane++)
                    {
                        if (lane == gap)
                            continue;

                        float y = Mathf.Lerp(arena.yMin + inputHeight, arena.yMax, (lane + 0.5f) / 4f);
                        float direction = (lane + sent) % 2 == 0 ? 1f : -1f;
                        float x = direction > 0f ? arena.xMin + size.x * 0.5f : arena.xMax - size.x * 0.5f;
                        var bubble = Instantiate(bubblePrefab, effects.Parent);
                        var rect = (RectTransform)bubble.transform;
                        ILoveYouPatternEffects.Place(rect, new Vector2(x, y), size);
                        bubble.GetComponent<BoxCollider2D>().size = rect.rect.size;
                        bubble.Init(boss.Range, null);
                        active.Add((bubble, direction));
                    }

                    sent++;
                    nextWaveAt = Time.time + waveInterval;
                }

                for (int i = active.Count - 1; i >= 0; i--)
                {
                    var (bubble, direction) = active[i];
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
                        effects.HitPlayer(from);
                        if (boss.Player == null)
                            yield break;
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
    }
}
