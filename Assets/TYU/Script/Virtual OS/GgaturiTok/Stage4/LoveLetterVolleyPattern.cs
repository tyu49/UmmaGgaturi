using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class LoveLetterVolleyPattern : ILoveYouAttackPattern
    {
        [SerializeField] private LineRenderer aimLinePrefab;
        [SerializeField] private Sprite letterSprite;
        [SerializeField, Min(0f)] private float aimTime = 1f;
        [SerializeField, Min(0.01f)] private float parryWindow = 0.10f;
        [SerializeField, Min(0.01f)] private float parryCooldown = 0.12f;
        [SerializeField, Min(1)] private int allParriedBonusDamage = 18;

        private static readonly float[] ShotSpeeds = { 590f, 740f, 535f, 810f, 670f };
        private static readonly float[] ShotGaps = { 0.19f, 0.27f, 0.14f, 0.24f };

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            var line = Instantiate(aimLinePrefab, effects.Parent);
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = effects.Units(5f);
            line.textureScale = new Vector2(1f / effects.Units(42f), line.textureScale.y);
            line.sortingOrder = 15;

            var shots = new List<ILoveYouPatternEffects.Shot>(ShotSpeeds.Length);
            var reflected = new HashSet<ILoveYouPatternEffects.Shot>();
            float nextShot = Time.time + aimTime;
            float parryUntil = float.NegativeInfinity;
            float nextParry = float.NegativeInfinity;
            int fired = 0;
            int parried = 0;
            var guard = effects.Show("Parry window", effects.PlayerPosition, Vector2.one * effects.Units(58f), new Color(0.3f, 0.77f, 1f, 0.42f));
            guard.gameObject.SetActive(false);

            while (fired < ShotSpeeds.Length || shots.Count > 0)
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
                guard.gameObject.SetActive(now < parryUntil);

                if (fired < ShotSpeeds.Length)
                {
                    Vector3 depth = Camera.main == null ? Vector3.zero : -Camera.main.transform.forward * 0.03f;
                    float z = effects.Parent.position.z;
                    line.SetPosition(0, new Vector3(origin.x, origin.y, z) + depth);
                    line.SetPosition(1, new Vector3(target.x, target.y, z) + depth);
                    if (now >= nextShot)
                    {
                        var direction = (target - origin).normalized;
                        if (direction == Vector2.zero)
                            direction = Vector2.down;

                        shots.Add(effects.Fire("Love Letter", origin, direction, effects.Units(ShotSpeeds[fired]), effects.Units(18f),
                            new Color32(255, 139, 169, 255), letterSprite));
                        fired++;
                        if (fired == ShotSpeeds.Length)
                            line.enabled = false;
                        else
                            nextShot = now + ShotGaps[fired - 1];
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
                        shot.Reflect(origin);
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

                    shot.Remove();
                    shots.RemoveAt(i);
                }

                yield return null;
            }

            boss.SetVolleyResult(parried);
            if (parried == ShotSpeeds.Length)
                boss.TakeDamage(allParriedBonusDamage, boss.Player.transform.position, interrupt: false);
        }
    }
}
