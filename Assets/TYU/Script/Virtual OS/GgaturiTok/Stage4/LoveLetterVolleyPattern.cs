using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class LoveLetterVolleyPattern : ILoveYouAttackPattern
    {
        private const int ShotCount = 5;
        private static readonly FieldInfo AvailableDashTimeField =
            typeof(PlayerAgent).GetField("_availableDashTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static Texture2D _fallbackDashTexture;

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

        private PlayerAgent _parryBoundPlayer;
        private bool _previousRightClickDash = true;
        private float _previousAvailableDashTime;
        private bool _rightClickParryRequested;

        protected override IEnumerator Run(Boss_ILOVEYOU boss)
        {
            var effects = CreateEffects(boss);
            // 월드 스페이스 LineRenderer 대신 캔버스 UI 점선(RawImage)을 사용해 창 가림과 렌더 모드 불일치를 원천 차단합니다.
            var aimLine = CreateCanvasAimLine(effects);
            float baseLineWidth = effects.ScaledUnits(6f);
            float dashTileLength = Mathf.Max(12f, effects.ScaledUnits(40f));

            int shotCount = ShotCount + boss.BonusProjectileCount;
            var shots = new List<ILoveYouPatternEffects.Shot>(shotCount);
            var reflected = new HashSet<ILoveYouPatternEffects.Shot>();
            float nextShot = Time.time + aimTime * Random.Range(0.82f, 1.08f);
            SoundManager.Play(SoundType.LoveLetterAim);
            float parryUntil = float.NegativeInfinity;
            float nextParry = float.NegativeInfinity;
            int fired = 0;
            int parried = 0;

            BeginParryInputOverride(boss.Player);

            var guard = effects.Show("Parry window", effects.PlayerPosition, Vector2.one * effects.ScaledUnits(86f),
                new Color(0.32f, 0.86f, 1f, 0.65f), parryWindowSprite);
            guard.preserveAspect = true;
            guard.gameObject.SetActive(false);

            while (fired < shotCount || shots.Count > 0)
            {
                if (boss.Player == null)
                {
                    RestoreParryInputOverride();
                    yield break;
                }

                float now = Time.time;
                SuppressPlayerDash(boss.Player, now);

                Vector2 target = effects.PlayerPosition;
                Vector2 origin = boss.transform.position;
                bool parryTriggered = ConsumeParryInput();
                if (parryTriggered && now >= nextParry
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

                if (fired < shotCount)
                {
                    float remain = Mathf.Clamp01(nextShot - now);
                    float pulse = 1f + Mathf.Sin(now * 24f) * 0.25f + (1f - remain) * 0.32f;
                    UpdateCanvasAimLine(aimLine, origin, target, baseLineWidth * pulse, dashTileLength, now);

                    if (now >= nextShot)
                    {
                        var direction = (target - origin).normalized;
                        if (direction == Vector2.zero)
                            direction = Vector2.down;

                        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                        effects.PlayBurst(muzzleBurstFx, origin, angle, effects.ProjectileFx(impactFxScale * 0.72f));
                        SoundManager.Play(SoundType.LoveLetterFire);

                        // 매 발사마다 빠르고 변칙적인 탄속을 무작위로 선택합니다 (전투 공간 비율에 맞춰 스케일링).
                        float shotSpeed = Random.Range(minShotSpeed, Mathf.Max(minShotSpeed, maxShotSpeed));
                        shots.Add(effects.Fire(
                            "Love Letter",
                            origin,
                            direction,
                            effects.ScaledUnits(shotSpeed),
                            effects.ProjectileUnits(20f),
                            new Color32(255, 165, 196, 255),
                            letterSprite,
                            letterTrailFx,
                            effects.ProjectileFx(letterFxScale),
                            hitImpactFx,
                            effects.ProjectileFx(impactFxScale),
                            rotateToVelocity: true));

                        fired++;
                        if (fired == shotCount)
                            aimLine.enabled = false;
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
                    if (!returning && now < parryUntil && ILoveYouPatternEffects.Crosses(from, shot.Position, target, effects.ProjectileUnits(32f)))
                    {
                        shot.Reflect(origin, shot.Position, reflectedTrailFx, parryImpactFx, effects.ProjectileFx(impactFxScale * 1.15f));
                        SoundManager.Play(SoundType.LoveLetterParry);
                        reflected.Add(shot);
                        parried++;
                        parryUntil = float.NegativeInfinity;
                        continue;
                    }

                    var hitCenter = returning ? origin : target;
                    float hitRadius = shot.Radius + effects.ScaledUnits(returning ? 32f : 9f);
                    bool hit = ILoveYouPatternEffects.Crosses(from, shot.Position, hitCenter, hitRadius);
                    if (hit)
                    {
                        if (returning)
                            boss.TakeDamage(Mathf.Max(1, boss.AttackDamage), from, interrupt: false);
                        else
                            effects.HitPlayer(from);

                        if (boss.Player == null)
                        {
                            RestoreParryInputOverride();
                            yield break;
                        }
                    }
                    else if (!returning && effects.TryHitClone(from, shot.Position, shot.Radius, out _))
                    {
                        hit = true;
                    }

                    if (!hit && !shot.Expired && effects.Bounds.Contains(shot.Position))
                        continue;

                    reflected.Remove(shot);
                    shot.Remove(
                        playHitFx: hit,
                        overrideImpactFx: returning ? bossReflectHitFx : hitImpactFx,
                        overrideImpactScale: effects.ProjectileFx(returning ? impactFxScale * 1.25f : impactFxScale));
                    shots.RemoveAt(i);
                }

                yield return null;
            }

            RestoreParryInputOverride();

            boss.SetVolleyResult(parried);
            if (parried == shotCount)
            {
                effects.PlayBurst(parryImpactFx, boss.transform.position, 0f, effects.ScaledFx(impactFxScale * 1.5f));
                boss.TakeDamage(allParriedBonusDamage, boss.Player.transform.position, interrupt: false, isCritical: true);
            }
        }

        protected override void OnCancelled()
        {
            base.OnCancelled();
            RestoreParryInputOverride();
        }

        protected override void OnDisable()
        {
            RestoreParryInputOverride();
            base.OnDisable();
        }

        private void BeginParryInputOverride(PlayerAgent player)
        {
            RestoreParryInputOverride();
            if (player == null)
                return;

            _parryBoundPlayer = player;
            _previousRightClickDash = player.RightClickDash;
            _previousAvailableDashTime = AvailableDashTimeField != null
                ? (float)AvailableDashTimeField.GetValue(player)
                : 0f;
            _rightClickParryRequested = false;

            player.RightClickDash = false;
            player.RightClickPressed += OnRightClickParryPressed;
            SuppressPlayerDash(player, Time.time);
        }

        private void RestoreParryInputOverride()
        {
            _rightClickParryRequested = false;
            if (_parryBoundPlayer == null)
                return;

            var player = _parryBoundPlayer;
            _parryBoundPlayer = null;

            player.RightClickPressed -= OnRightClickParryPressed;
            player.RightClickDash = _previousRightClickDash;
            if (AvailableDashTimeField != null)
                AvailableDashTimeField.SetValue(player, Mathf.Min(_previousAvailableDashTime, Time.time));
        }

        private static void SuppressPlayerDash(PlayerAgent player, float now)
        {
            if (player == null || AvailableDashTimeField == null)
                return;

            AvailableDashTimeField.SetValue(player, now + 1f);
        }

        private void OnRightClickParryPressed()
        {
            _rightClickParryRequested = true;
        }

        private bool ConsumeParryInput()
        {
            bool pressed = _rightClickParryRequested
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            _rightClickParryRequested = false;
            return pressed;
        }

        private float PickIrregularDelay()
        {
            float lo = Mathf.Min(minShotGap, maxShotGap);
            float hi = Mathf.Max(minShotGap, maxShotGap);
            float mid = Mathf.Lerp(lo, hi, 0.35f);
            // 빠른 연타와 엇박자 지연이 변칙적으로 섞이도록 이봉 분포로 샘플링합니다.
            return Random.value < 0.55f ? Random.Range(lo, mid) : Random.Range(mid, hi);
        }

        private RawImage CreateCanvasAimLine(ILoveYouPatternEffects effects)
        {
            var go = new GameObject("Aim Line", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(effects.Parent, false);
            go.transform.SetAsFirstSibling();
            go.layer = effects.Parent.gameObject.layer;

            var raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = new Color(1f, 0.16f, 0.38f, 0.92f);

            Texture tex = null;
            if (aimLinePrefab != null && aimLinePrefab.sharedMaterial != null)
                tex = aimLinePrefab.sharedMaterial.mainTexture;
            raw.texture = tex != null ? tex : GetFallbackDashTexture();

            var rt = raw.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return raw;
        }

        private static void UpdateCanvasAimLine(RawImage line, Vector2 from, Vector2 to, float width, float tileLength, float now)
        {
            if (line == null)
                return;

            Vector2 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 1f)
            {
                line.enabled = false;
                return;
            }

            line.enabled = true;
            Vector2 center = (from + to) * 0.5f;
            ILoveYouPatternEffects.Place(line.rectTransform, center, new Vector2(dist, width));
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

            float repeat = Mathf.Max(1f, dist / Mathf.Max(1f, tileLength));
            float scroll = -(now * 2.4f) % 1f;
            line.uvRect = new Rect(scroll, 0f, repeat, 1f);
        }

        private static Texture2D GetFallbackDashTexture()
        {
            if (_fallbackDashTexture != null)
                return _fallbackDashTexture;

            const int w = 32;
            const int h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ILoveYou_UI_AimDash",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                bool coreY = y >= 1 && y <= h - 2;
                for (int x = 0; x < w; x++)
                {
                    bool dash = x < 18;
                    byte a = (byte)(dash ? (coreY ? 255 : 150) : 0);
                    pixels[y * w + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _fallbackDashTexture = tex;
            return _fallbackDashTexture;
        }
    }
}
