using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    /// <summary>
    /// ILOVEYOU 보스의 상태별(기본/강화 분노/약화 당황) 외형, 표정 심볼, 글로우 및 상시 파티클 오라를 전담합니다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ILoveYouBossVisual : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Boss_ILOVEYOU boss;
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private Graphic bodyGraphic;
        [SerializeField] private Graphic glowGraphic;
        [SerializeField] private Graphic frameGraphic;
        [SerializeField] private Graphic noiseOverlay;
        [SerializeField] private TMP_Text faceLabel;
        [SerializeField] private TMP_Text badgeLabel;

        [Header("Particle Effects (EffectPlayer)")]
        [SerializeField] private EffectPlayer normalAuraFx;
        [SerializeField] private EffectPlayer enragedAuraFx;
        [SerializeField] private EffectPlayer weakenedAuraFx;
        [SerializeField] private EffectPlayer hitBurstFx;
        [SerializeField] private EffectPlayer deathBurstFx;
        [SerializeField, Min(0.05f)] private float auraScale = 0.85f;
        [SerializeField, Min(0.05f)] private float hitScale = 0.55f;
        [SerializeField, Min(0.05f)] private float deathScale = 1.15f;

        [Header("Colors")]
        [SerializeField] private Color normalBodyColor = new(1f, 0.55f, 0.72f, 1f);
        [SerializeField] private Color enragedBodyColor = new(1f, 0.22f, 0.34f, 1f);
        [SerializeField] private Color weakenedBodyColor = new(0.45f, 0.82f, 1f, 1f);
        [SerializeField] private Color normalGlowColor = new(1f, 0.24f, 0.54f, 0.42f);
        [SerializeField] private Color enragedGlowColor = new(1f, 0.1f, 0.2f, 0.65f);
        [SerializeField] private Color weakenedGlowColor = new(0.22f, 0.72f, 1f, 0.55f);

        private EffectPlayer _activeAura;
        private Boss_ILOVEYOU.BossMood _currentMood = Boss_ILOVEYOU.BossMood.Normal;
        private float _hitFlashTimer;
        private float _punchTimer;
        private Vector2 _baseAnchoredPos;
        private bool _hasBasePos;

        private void Awake()
        {
            if (boss == null)
                boss = GetComponent<Boss_ILOVEYOU>();
            if (visualRoot != null)
            {
                _baseAnchoredPos = visualRoot.anchoredPosition;
                _hasBasePos = true;
            }
        }

        private void OnEnable()
        {
            if (boss == null)
                return;

            boss.MoodChanged += HandleMoodChanged;
            boss.Damaged += HandleDamaged;
            boss.Died += HandleDied;
            ApplyMood(boss.CurrentMood, forceAuraRefresh: true);
        }

        private void OnDisable()
        {
            if (boss != null)
            {
                boss.MoodChanged -= HandleMoodChanged;
                boss.Damaged -= HandleDamaged;
                boss.Died -= HandleDied;
            }

            ReleaseAura();
        }

        private void LateUpdate()
        {
            // UIEffectCamera가 Start 시점에 초기화되는 경우 첫 유효 프레임에 오라를 보강 생성합니다.
            if (_activeAura == null && isActiveAndEnabled && boss != null && !boss.IsDead)
                SpawnAuraFor(_currentMood);

            UpdateMotion();
            UpdateHitFlash();
        }

        private void HandleMoodChanged(Boss_ILOVEYOU.BossMood mood) => ApplyMood(mood, forceAuraRefresh: false);

        private void HandleDamaged(Vector2 hitFrom)
        {
            _hitFlashTimer = 0.11f;
            _punchTimer = 0.16f;
            float s = boss != null ? boss.ArenaScale : 1f;
            ILoveYouFxPlayer.Play(hitBurstFx, transform.position, Random.Range(0f, 360f), hitScale * s);
        }

        private void HandleDied(AbstractEnemy _)
        {
            ReleaseAura();
            float s = boss != null ? boss.ArenaScale : 1f;
            ILoveYouFxPlayer.Play(deathBurstFx, transform.position, 0f, deathScale * s);
        }

        private void ApplyMood(Boss_ILOVEYOU.BossMood mood, bool forceAuraRefresh)
        {
            bool changed = _currentMood != mood;
            _currentMood = mood;

            Color bodyColor;
            Color glowColor;
            Color frameColor;
            string faceText;
            string badgeText;

            switch (mood)
            {
                case Boss_ILOVEYOU.BossMood.Enraged:
                    bodyColor = enragedBodyColor;
                    glowColor = enragedGlowColor;
                    frameColor = new Color(1f, 0.18f, 0.28f, 0.95f);
                    faceText = ">:[";
                    badgeText = "ANGRY !!";
                    break;
                case Boss_ILOVEYOU.BossMood.Weakened:
                    bodyColor = weakenedBodyColor;
                    glowColor = weakenedGlowColor;
                    frameColor = new Color(0.32f, 0.84f, 1f, 0.95f);
                    faceText = "O_O;";
                    badgeText = "FLUSTERED ?";
                    break;
                default:
                    bodyColor = normalBodyColor;
                    glowColor = normalGlowColor;
                    frameColor = new Color(1f, 0.34f, 0.62f, 0.9f);
                    faceText = "♥";
                    badgeText = "ILOVEYOU.vbs";
                    break;
            }

            if (bodyGraphic != null)
                bodyGraphic.color = bodyColor;
            if (glowGraphic != null)
                glowGraphic.color = glowColor;
            if (frameGraphic != null)
                frameGraphic.color = frameColor;
            if (noiseOverlay != null)
                noiseOverlay.color = mood == Boss_ILOVEYOU.BossMood.Enraged
                    ? new Color(1f, 0.25f, 0.35f, 0.95f)
                    : mood == Boss_ILOVEYOU.BossMood.Weakened
                        ? new Color(0.35f, 0.85f, 1f, 0.75f)
                        : new Color(1f, 0.45f, 0.7f, 0.65f);

            if (faceLabel != null)
            {
                faceLabel.text = faceText;
                faceLabel.color = mood == Boss_ILOVEYOU.BossMood.Weakened
                    ? new Color32(190, 240, 255, 255)
                    : new Color32(255, 232, 242, 255);
            }

            if (badgeLabel != null)
            {
                badgeLabel.text = badgeText;
                badgeLabel.color = new Color32(255, 244, 248, 255);
            }

            if (changed || forceAuraRefresh)
                SpawnAuraFor(mood);
        }

        private void SpawnAuraFor(Boss_ILOVEYOU.BossMood mood)
        {
            ReleaseAura();
            EffectPlayer target = mood switch
            {
                Boss_ILOVEYOU.BossMood.Enraged => enragedAuraFx != null ? enragedAuraFx : normalAuraFx,
                Boss_ILOVEYOU.BossMood.Weakened => weakenedAuraFx != null ? weakenedAuraFx : normalAuraFx,
                _ => normalAuraFx
            };

            if (target == null)
                return;

            float s = boss != null ? boss.ArenaScale : 1f;
            _activeAura = ILoveYouFxPlayer.Play(target, transform.position, 0f, auraScale * s, transform, Vector2.zero, 0f, this);
        }

        private void ReleaseAura()
        {
            ILoveYouFxPlayer.Release(_activeAura, this);
            _activeAura = null;
        }

        private void UpdateMotion()
        {
            if (visualRoot == null || !_hasBasePos)
                return;

            float t = Time.time;
            Vector2 offset = new(0f, Mathf.Sin(t * 3.2f) * 3.5f);
            float pulse = 1f + Mathf.Sin(t * 4.5f) * 0.025f;

            if (_currentMood == Boss_ILOVEYOU.BossMood.Enraged)
            {
                offset += new Vector2(Mathf.Sin(t * 47f) * 2.4f, Mathf.Cos(t * 53f) * 2.1f);
                pulse = 1.05f + Mathf.Sin(t * 14f) * 0.04f;
            }
            else if (_currentMood == Boss_ILOVEYOU.BossMood.Weakened)
            {
                offset += new Vector2(Mathf.Sin(t * 28f) * 1.6f, 0f);
                pulse = 0.96f + Mathf.Sin(t * 7f) * 0.02f;
            }

            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - Time.deltaTime);
                float p = _punchTimer / 0.16f;
                pulse += p * 0.14f;
            }

            visualRoot.anchoredPosition = _baseAnchoredPos + offset;
            visualRoot.localScale = new Vector3(pulse, pulse, 1f);

            if (glowGraphic != null)
            {
                Color c = glowGraphic.color;
                float baseA = _currentMood == Boss_ILOVEYOU.BossMood.Enraged ? 0.62f
                            : _currentMood == Boss_ILOVEYOU.BossMood.Weakened ? 0.48f : 0.38f;
                c.a = baseA + Mathf.Sin(t * (_currentMood == Boss_ILOVEYOU.BossMood.Enraged ? 12f : 4f)) * 0.12f;
                glowGraphic.color = c;
            }
        }

        private void UpdateHitFlash()
        {
            if (bodyGraphic == null)
                return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
                bodyGraphic.color = Color.Lerp(GetBaseBodyColor(), Color.white, _hitFlashTimer / 0.11f);
            }
        }

        private Color GetBaseBodyColor() => _currentMood switch
        {
            Boss_ILOVEYOU.BossMood.Enraged => enragedBodyColor,
            Boss_ILOVEYOU.BossMood.Weakened => weakenedBodyColor,
            _ => normalBodyColor
        };
    }
}
