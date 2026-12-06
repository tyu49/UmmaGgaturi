using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class LoveLetterVolleyPattern : ILoveYouAttackPattern
    {
        private const int ShotCount = 5;

        [SerializeField] private LineRenderer aimLinePrefab;
        [SerializeField] private Sprite letterSprite;
        [SerializeField] private Sprite parryWindowSprite;
        [SerializeField, Min(0f)] private float aimTime = 0.85f;
        [SerializeField, Min(0.01f)] private float parryWindow = 0.10f;
        [SerializeField, Min(0.01f)] private float parryCooldown = 0.12f;
        [SerializeField, Min(1)] private int allParriedBonusDamage = 18;
        [SerializeField, Min(100f)] private float minShotSpeed = 760f;
        [SerializeField, Min(100f)] private float maxShotSpeed = 1120f;
        [SerializeField, Min(0.03f)] private float minShotGap = 0.08f;
        [SerializeField, Min(0.05f)] private float maxShotGap = 0.34f;

        [Header("Visual Effects")]
        [SerializeField] private EffectPlayer letterTrailFx;
        [SerializeField] private EffectPlayer reflectedTrailFx;
        [SerializeField] private EffectPlayer muzzleBurstFx;
        [SerializeField] private EffectPlayer parryImpactFx;
        [SerializeField] private EffectPlayer hitImpactFx;
        [SerializeField] private EffectPlayer bossReflectHitFx;
        [SerializeField, Min(0.05f)] private float letterFxScale = 0.45f;
        [SerializeField, Min(0.05f)] private float impactFxScale = 0.52f;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            var line = Instantiate(aimLinePrefab, effects.Parent);
            line.useWorldSpace = true;
            line.positionCount = 2;
            float baseLineWidth = effects.Units(5f);
            line.widthMultiplier = baseLineWidth;
            line.textureScale = new Vector2(1f / effects.Units(42f), line.textureScale.y);
            line.sortingOrder = 15;
            line.startColor = new Color(1f, 0.18f, 0.36f, 0.92f);
            line.endColor = new Color(1f, 0.42f, 0.58f, 0.72f);

            var shots = new List<ILoveYouPatternEffects.Shot>(ShotCount);
            var reflected = new HashSet<ILoveYouPatternEffects.Shot>();
            float nextShot = Time.time + aimTime * Random.Range(0.82f, 1.08f);
            float parryUntil = float.NegativeInfinity;
            float nextParry = float.NegativeInfinity;
            int fired = 0;
            int parried = 0;

            var guard = effects.Show("Parry window", effects.PlayerPosition, Vector2.one * effects.Units(66f),
                new Color(0.32f, 0.86f, 1f, 0.65f), parryWindowSprite);
            guard.preserveAspect = true;
            guard.gameObject.SetActive(false);

            while (fired < ShotCount || shots.Count > 0)
            {
                if (boss.Player == null)
                    yield break;

                float now = Time.time;
                Vector2 target = effects.PlayerPosition;
                Vector2 origin = boss.transform.position;
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && now >= nextParry
                    && Time.timeScale > 0f && !boss.Player.InputLocked && !boss.Player.IsDashing && !boss.Player.Status.IsStunned)
                {
                    parryUntil = now + parryWindow;
                    nextParry = now + parryCooldown;
                }

                guard.transform.position = new Vector3(target.x, target.y, guard.transform.position.z);
                bool parryActive = now < parryUntil;
                guard.gameObject.SetActive(parryActive);
                if (parryActive)
                {
                    float gPulse = 1f + Mathf.Sin(now * 28f) * 0.08f;
                    guard.rectTransform.localScale = new Vector3(gPulse, gPulse, 1f);
                }

                if (fired < ShotCount)
                {
                    Vector3 depth = Camera.main == null ? Vector3.zero : -Camera.main.transform.forward * 0.03f;
                    float z = effects.Parent.position.z;
                    line.SetPosition(0, new Vector3(origin.x, origin.y, z) + depth);
                    line.SetPosition(1, new Vector3(target.x, target.y, z) + depth);

                    float remain = Mathf.Clamp01(nextShot - now);
                    float pulse = 1f + Mathf.Sin(now * 24f) * 0.28f + (1f - remain) * 0.35f;
                    line.widthMultiplier = baseLineWidth * pulse;

                    if (now >= nextShot)
                    {
                        var direction = (target - origin).normalized;
                        if (direction == Vector2.zero)
                            direction = Vector2.down;

                        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                        effects.PlayBurst(muzzleBurstFx, origin, angle, impactFxScale * 0.72f);

                        // 매 발사마다 빠르고 변칙적인 탄속을 무작위로 선택합니다.
                        float shotSpeed = Random.Range(minShotSpeed, Mathf.Max(minShotSpeed, maxShotSpeed));
                        shots.Add(effects.Fire(
                            "Love Letter",
                            origin,
                            direction,
                            effects.Units(shotSpeed),
                            effects.Units(20f),
                            new Color32(255, 165, 196, 255),
                            letterSprite,
                            letterTrailFx,
                            letterFxScale,
                            hitImpactFx,
                            impactFxScale,
                            rotateToVelocity: true));

                        fired++;
                        if (fired == ShotCount)
                            line.enabled = false;
                        else
                            nextShot = now + PickIrregularDelay();
                    }
                }

                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    var shot = shots[i];
                    Vector2 from = shot.Position;
                    bool returning = reflected.Contains(shot);
                    if (returning)
                        shot.Velocity = (origin - from).normalized * shot.Velocity.magnitude;

                    shot.Move();
                    if (!returning && now < parryUntil && ILoveYouPatternEffects.Crosses(from, shot.Position, target, effects.Units(32f)))
                    {
                        shot.Reflect(origin, shot.Position, reflectedTrailFx, parryImpactFx, impactFxScale * 1.15f);
                        reflected.Add(shot);
                        parried++;
                        parryUntil = float.NegativeInfinity;
                        continue;
                    }

                    var hitCenter = returning ? origin : target;
                    float hitRadius = shot.Radius + effects.Units(returning ? 32f : 9f);
                    bool hit = ILoveYouPatternEffects.Crosses(from, shot.Position, hitCenter, hitRadius);
                    if (hit)
                    {
                        if (returning)
                            boss.TakeDamage(Mathf.Max(1, boss.AttackDamage), from, interrupt: false);
                        else
                            effects.HitPlayer(from);

                        if (boss.Player == null)
                            yield break;
                    }

                    if (!hit && !shot.Expired && effects.Bounds.Contains(shot.Position))
                        continue;

                    reflected.Remove(shot);
                    shot.Remove(
                        playHitFx: hit,
                        overrideImpactFx: returning ? bossReflectHitFx : hitImpactFx,
                        overrideImpactScale: returning ? impactFxScale * 1.25f : impactFxScale);
                    shots.RemoveAt(i);
                }

                yield return null;
            }

            boss.SetVolleyResult(parried);
            if (parried == ShotCount)
            {
                effects.PlayBurst(parryImpactFx, boss.transform.position, 0f, impactFxScale * 1.5f);
                boss.TakeDamage(allParriedBonusDamage, boss.Player.transform.position, interrupt: false);
            }
        }

        private float PickIrregularDelay()
        {
            float lo = Mathf.Min(minShotGap, maxShotGap);
            float hi = Mathf.Max(minShotGap, maxShotGap);
            float mid = Mathf.Lerp(lo, hi, 0.35f);
            // 빠른 연타와 엇박자 지연이 변칙적으로 섞이도록 이봉 분포로 샘플링합니다.
            return Random.value < 0.55f ? Random.Range(lo, mid) : Random.Range(mid, hi);
        }
    }
}
