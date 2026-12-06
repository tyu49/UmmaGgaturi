using System.Collections.Generic;
using System.IO;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4.Editor
{
    /// <summary>
    /// Assets/TYU 내부 전용 ILOVEYOU 보스·탄막 외형 및 파티클 프리팹/머티리얼을 일괄 생성·바인딩합니다.
    /// Assets/TYU 외부 에셋은 읽기 전용 참조만 수행하며 절대 수정하지 않습니다.
    /// </summary>
    public static class ILoveYouFxBuilder
    {
        private const string LAST_DIR = "Assets/TYU/DataBase/GgaturiTok/Last";
        private const string FX_DIR = LAST_DIR + "/FX";
        private const string MAT_DIR = FX_DIR + "/Materials";
        private const string BOSS_PREFAB = LAST_DIR + "/Boss_ILOVEYOU.prefab";
        private const string BUBBLE_PREFAB = LAST_DIR + "/Infected Message Bubble.prefab";
        private const string KKATURITALK_PREFAB = LAST_DIR + "/KKaturiTalk_Layout Edited - ILOVEYOU.prefab";
        private const string OVERLAY_PREFAB = LAST_DIR + "/ILoveYouChatOverlay.prefab";
        private const string NOISE_MAT_PATH = LAST_DIR + "/ILoveYouWarningNoise.mat";
        private const string BOSS_TEST_SCENE = "Assets/TYU/Scene/ILOVEYOU_BossTest.unity";

        // Assets/TYU 전용 Alpha-Blended 쉐이더 (밝은 까투리톡 배경 위 고대비 렌더링)
        private const string SHADER_COMBAT_ENERGY = "TYU/Particles/ILoveYouCombatEnergy";
        private const string SHADER_EFFECT_OVERLAY = "SUNFISHH/EffectOverlay";
        private const string SPRITE_MAIL = "Assets/TYU/DataBase/Mail/MailIcon.png";
        private const string SPRITE_BUBBLE_NPC = "Assets/_UmmaGgaturi_Resourse/Prefab/UI/KKaturiTalk/Sprites/BubbleNpc.png";
        private const string SPRITE_BUBBLE_PLAYER = "Assets/_UmmaGgaturi_Resourse/Prefab/UI/KKaturiTalk/Sprites/BubblePlayer.png";
        private const string SPRITE_SHIELD = "Assets/_UmmaGgaturi_Resourse/Sprite/Player/RetroShieldCursor_Quartered.png";
        private const string FONT_HANGUL = "Assets/TextMesh Pro/08.fonts/MaruMinyaHangul 1 SDF.asset";

        private const string SORTING_LAYER = "UnderEffect";

        private sealed class FxSet
        {
            public EffectPlayer BossAuraNormal;
            public EffectPlayer BossAuraEnraged;
            public EffectPlayer BossAuraWeakened;
            public EffectPlayer LetterProjectile;
            public EffectPlayer LetterReflected;
            public EffectPlayer ParryImpact;
            public EffectPlayer HitBurst;
            public EffectPlayer HeartBullet;
            public EffectPlayer BubbleWarning;
            public EffectPlayer BubbleExplosion;
            public EffectPlayer RushTrail;
            public EffectPlayer CorruptionZone;

            public EffectPlayer[] All() => new[]
            {
                BossAuraNormal, BossAuraEnraged, BossAuraWeakened,
                LetterProjectile, LetterReflected, ParryImpact,
                HitBurst, HeartBullet, BubbleWarning,
                BubbleExplosion, RushTrail, CorruptionZone
            };
        }

        [MenuItem("TYU/Stage4/Build ILOVEYOU Visuals & FX")]
        public static void BuildAll()
        {
            EnsureFolder(FX_DIR);
            EnsureFolder(MAT_DIR);

            Shader energyShader = Shader.Find(SHADER_COMBAT_ENERGY);
            if (energyShader == null)
            {
                Debug.LogError($"[ILoveYouFxBuilder] Shader not found: {SHADER_COMBAT_ENERGY}");
                return;
            }

            var fx = BuildAllFxPrefabs(energyShader);
            UpgradeBubblePrefab(fx);
            UpgradeBossPrefab(fx);
            EnsureTestSceneFxRig(fx);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ILoveYouFxBuilder] ILOVEYOU 보스·탄막 외형 및 12종 파티클 프리팹 생성·바인딩 완료");
        }

        private static FxSet BuildAllFxPrefabs(Shader shader)
        {
            var set = new FxSet();

            // 공용 컬러 팔레트 (Alpha-Blended 고대비: 밝은 까투리톡 배경 위에서 선명하게 출력)
            Color pinkHot = new(0.98f, 0.14f, 0.48f, 1f);
            Color crimsonHot = new(0.88f, 0.06f, 0.22f, 1f);
            Color magentaGlitch = new(0.76f, 0.08f, 0.58f, 1f);
            Color whiteHot = new(1f, 0.92f, 0.96f, 1f);
            Color cyanParry = new(0.02f, 0.68f, 0.95f, 1f);
            Color iceWeak = new(0.08f, 0.48f, 0.88f, 1f);
            Color cyanWhite = new(0.72f, 0.96f, 1f, 1f);

            // 1. Boss Aura - Normal (외곽 핑크/마젠타 프레임 + 도트 링 + 부유 바이너리/스파크)
            set.BossAuraNormal = CreateFxPrefab("FX_ILoveYou_BossAura_Normal", root =>
            {
                var mFrame = MakeMat(shader, "Mat_ILoveYou_BossFrame_Normal", 9, pinkHot, 1.15f, 11.3f);
                var mRing = MakeMat(shader, "Mat_ILoveYou_BossRing_Normal", 1, magentaGlitch, 1.1f, 4.7f);
                var mBloom = MakeMat(shader, "Mat_ILoveYou_BossBloom_Normal", 13, new Color(0.95f, 0.16f, 0.46f, 0.22f), 1.0f, 2.1f);
                var mBin = MakeMat(shader, "Mat_ILoveYou_Binary_Pink", 4, pinkHot, 1.1f, 7.2f);
                var mMote = MakeMat(shader, "Mat_ILoveYou_Mote_Pink", 0, crimsonHot, 1.15f, 19.4f);

                AddSingleLoop(root, "GlowBloom", mBloom, 1.85f, 0.35f, 2.2f, 10, new Color(1f, 1f, 1f, 0.55f));
                AddSingleLoop(root, "BrokenFrame", mFrame, 1.65f, 0.12f, 1.8f, 14, new Color(1f, 1f, 1f, 0.85f));
                AddSingleLoop(root, "GlitchRing", mRing, 1.92f, -0.45f, 2.0f, 16, new Color(1f, 1f, 1f, 0.8f));
                AddAmbientScatter(root, "FloatingBinary", mBin, 0.11f, 0.2f, 0.75f, 1.35f, 0.98f, 9f, 0.18f, 20, ringOnly: true);
                AddAmbientScatter(root, "PinkMotes", mMote, 0.08f, 0.16f, 0.55f, 1.1f, 0.92f, 14f, 0.28f, 24, ringOnly: true);
            });

            // 2. Boss Aura - Enraged (분노 진홍색 외곽 글리치 링 + 소형 팝업/스캔라인 + 십자 스파크 — 본체 가림 없음)
            set.BossAuraEnraged = CreateFxPrefab("FX_ILoveYou_BossAura_Enraged", root =>
            {
                var mBloom = MakeMat(shader, "Mat_ILoveYou_BossBloom_Enraged", 13, new Color(0.92f, 0.06f, 0.2f, 0.28f), 1.05f, 3.3f);
                var mRing = MakeMat(shader, "Mat_ILoveYou_BossRing_Enraged", 8, crimsonHot, 1.2f, 6.2f);
                var mPopup = MakeMat(shader, "Mat_ILoveYou_Popup_Crimson", 14, crimsonHot, 1.15f, 8.9f);
                var mScan = MakeMat(shader, "Mat_ILoveYou_Scan_Crimson", 3, crimsonHot, 1.15f, 15.1f);
                var mFlare = MakeMat(shader, "Mat_ILoveYou_Flare_Crimson", 24, crimsonHot, 1.25f, 21.7f);
                var mStar = MakeMat(shader, "Mat_ILoveYou_Star_WhiteRed", 17, pinkHot, 1.25f, 33.2f);

                AddSingleLoop(root, "CrimsonBloom", mBloom, 2.05f, 0.6f, 1.4f, 10, new Color(1f, 1f, 1f, 0.6f));
                AddSingleLoop(root, "CrimsonWaveRing", mRing, 1.98f, 0.85f, 1.1f, 14, new Color(1f, 1f, 1f, 0.9f));
                AddAmbientScatter(root, "CorruptedPopups", mPopup, 0.16f, 0.26f, 0.3f, 0.58f, 1.06f, 6f, 0.18f, 18, ringOnly: true);
                AddAmbientScatter(root, "ErrorScanlines", mScan, 0.16f, 0.34f, 0.18f, 0.38f, 1.0f, 14f, 0.42f, 22, ringOnly: true);
                AddAmbientScatter(root, "RageFlares", mFlare, 0.14f, 0.26f, 0.28f, 0.58f, 0.96f, 12f, 0.62f, 26, ringOnly: true);
                AddAmbientScatter(root, "HotSparks", mStar, 0.1f, 0.2f, 0.22f, 0.45f, 0.9f, 10f, 0.78f, 28, ringOnly: true);
            });

            // 3. Boss Aura - Weakened (당황 푸른색 보안 프리즈 그리드 + 외곽 에러 X + 시안 링)
            set.BossAuraWeakened = CreateFxPrefab("FX_ILoveYou_BossAura_Weakened", root =>
            {
                var mBloom = MakeMat(shader, "Mat_ILoveYou_BossBloom_Weakened", 13, new Color(0.08f, 0.54f, 0.95f, 0.24f), 1.05f, 5.5f);
                var mGrid = MakeMat(shader, "Mat_ILoveYou_FreezeGrid_Blue", 7, iceWeak, 1.15f, 9.2f);
                var mRing = MakeMat(shader, "Mat_ILoveYou_WeakRing_Cyan", 1, cyanParry, 1.2f, 14.4f);
                var mCross = MakeMat(shader, "Mat_ILoveYou_ErrorCross_Blue", 11, iceWeak, 1.2f, 26.8f);

                AddSingleLoop(root, "WeakBloom", mBloom, 1.85f, -0.35f, 2.0f, 10, new Color(1f, 1f, 1f, 0.55f));
                AddSingleLoop(root, "FreezeGrid", mGrid, 1.66f, 0.08f, 1.8f, 14, new Color(1f, 1f, 1f, 0.85f));
                AddSingleLoop(root, "CyanRing", mRing, 1.94f, 0.45f, 1.6f, 18, new Color(1f, 1f, 1f, 0.85f));
                AddAmbientScatter(root, "ErrorCrosses", mCross, 0.12f, 0.22f, 0.45f, 0.88f, 0.98f, 9f, 0.22f, 22, ringOnly: true);
            });

            // 4. Love Letter Projectile (고대비 크림슨/핫핑크 3중 트레일 + 크레센트 헤드 + 색수차 글리치)
            set.LetterProjectile = CreateFxPrefab("FX_ILoveYou_LetterProjectile", root =>
            {
                var mWhiteTrail = MakeMat(shader, "Mat_ILoveYou_Letter_WhiteFilament", 22, whiteHot, 1.15f, 1.2f, tileable: 1f);
                var mFlowTrail = MakeMat(shader, "Mat_ILoveYou_Letter_FlowingPink", 23, pinkHot, 1.2f, 6.4f, tileable: 1f);
                var mAfterglow = MakeMat(shader, "Mat_ILoveYou_Letter_Afterglow", 20, crimsonHot, 1.1f, 12.1f, tileable: 1f);
                var mHead = MakeMat(shader, "Mat_ILoveYou_Letter_Head", 25, pinkHot, 1.2f, 18.2f);
                var mCrescent = MakeMat(shader, "Mat_ILoveYou_Letter_Crescent", 21, crimsonHot, 1.2f, 22.9f);
                var mGlitch = MakeMat(shader, "Mat_ILoveYou_Letter_Glitch", 3, magentaGlitch, 1.15f, 27.3f);
                var mMotes = MakeMat(shader, "Mat_ILoveYou_Letter_Motes", 0, crimsonHot, 1.2f, 34.5f);

                AddTrail(root, "Trail_WhiteHotFilament", mWhiteTrail, 0.16f, 0.12f, 32, new Color(1f, 0.94f, 0.97f, 0.95f), new Color(1f, 0.2f, 0.52f, 0f));
                AddTrail(root, "Trail_FlowingEnergy", mFlowTrail, 0.26f, 0.28f, 24, new Color(0.98f, 0.12f, 0.46f, 0.92f), new Color(0.85f, 0.04f, 0.28f, 0f));
                AddTrail(root, "Trail_DiffusedAfterglow", mAfterglow, 0.36f, 0.44f, 16, new Color(0.82f, 0.05f, 0.22f, 0.65f), new Color(0.55f, 0.02f, 0.18f, 0f));
                AddSingleLoop(root, "ProjectileHead", mHead, 0.46f, 0f, 0.5f, 34, new Color(1f, 1f, 1f, 0.92f));
                AddSingleLoop(root, "LuminousCrescent", mCrescent, 0.66f, 0f, 0.5f, 30, new Color(1f, 1f, 1f, 0.92f));
                AddTrailingParticles(root, "ChromaticGlitch", mGlitch, 0.14f, 0.28f, 0.18f, 0.34f, 22f, 0.35f, 26);
                AddTrailingParticles(root, "LightMotes", mMotes, 0.09f, 0.2f, 0.22f, 0.42f, 26f, 0.5f, 28);
            });

            // 5. Love Letter Reflected (패링 반사 시안/블루 고대비 트레일)
            set.LetterReflected = CreateFxPrefab("FX_ILoveYou_LetterReflected", root =>
            {
                var mWhiteTrail = MakeMat(shader, "Mat_ILoveYou_Reflect_WhiteFilament", 22, cyanWhite, 1.2f, 2.3f, tileable: 1f);
                var mFlowTrail = MakeMat(shader, "Mat_ILoveYou_Reflect_FlowingCyan", 23, cyanParry, 1.25f, 8.1f, tileable: 1f);
                var mAfterglow = MakeMat(shader, "Mat_ILoveYou_Reflect_Afterglow", 20, iceWeak, 1.15f, 14.5f, tileable: 1f);
                var mCrescent = MakeMat(shader, "Mat_ILoveYou_Reflect_Crescent", 21, cyanParry, 1.25f, 25.1f);
                var mMotes = MakeMat(shader, "Mat_ILoveYou_Reflect_Motes", 0, iceWeak, 1.2f, 39.2f);

                AddTrail(root, "Trail_WhiteHot", mWhiteTrail, 0.18f, 0.15f, 34, new Color(0.92f, 1f, 1f, 1f), new Color(0.05f, 0.72f, 1f, 0f));
                AddTrail(root, "Trail_FlowingCyan", mFlowTrail, 0.28f, 0.32f, 26, new Color(0.02f, 0.68f, 0.98f, 0.95f), new Color(0.05f, 0.38f, 0.92f, 0f));
                AddTrail(root, "Trail_Afterglow", mAfterglow, 0.40f, 0.48f, 18, new Color(0.08f, 0.46f, 0.92f, 0.68f), new Color(0.05f, 0.24f, 0.78f, 0f));
                AddSingleLoop(root, "ReflectedCrescent", mCrescent, 0.7f, 0f, 0.45f, 32, new Color(1f, 1f, 1f, 0.95f));
                AddTrailingParticles(root, "CyanSparks", mMotes, 0.1f, 0.22f, 0.2f, 0.38f, 30f, 0.65f, 30);
            });

            // 6. Parry Impact (시안/블루 고대비 픽셀 링 + 스타 플래시 + 방사형 스트리크)
            set.ParryImpact = CreateFxPrefab("FX_ILoveYou_ParryImpact", root =>
            {
                var mWave = MakeMat(shader, "Mat_ILoveYou_Parry_Ring", 8, cyanParry, 1.25f, 4.1f);
                var mStar = MakeMat(shader, "Mat_ILoveYou_Parry_Star", 17, cyanWhite, 1.3f, 10.6f);
                var mCross = MakeMat(shader, "Mat_ILoveYou_Parry_Cross", 24, iceWeak, 1.25f, 17.8f);
                var mStreak = MakeMat(shader, "Mat_ILoveYou_Parry_Streak", 19, cyanParry, 1.25f, 23.4f);
                var mBloom = MakeMat(shader, "Mat_ILoveYou_Parry_Bloom", 13, new Color(0.05f, 0.65f, 0.98f, 0.45f), 1.1f, 29.9f);

                AddExpandingBurst(root, "ParryWaveRing", mWave, 0.35f, 1.95f, 0.34f, 28, new Color(1f, 1f, 1f, 0.98f));
                AddExpandingBurst(root, "ParryStarFlash", mStar, 0.95f, 1.4f, 0.22f, 36, new Color(1f, 1f, 1f, 1f));
                AddExpandingBurst(root, "ParryCrossFlare", mCross, 0.55f, 1.55f, 0.28f, 32, new Color(1f, 1f, 1f, 0.95f));
                AddExpandingBurst(root, "ParryBloom", mBloom, 0.7f, 1.9f, 0.32f, 18, new Color(1f, 1f, 1f, 0.75f));
                AddRadialBurst(root, "ParryRadialStreaks", mStreak, 14, 0.14f, 0.32f, 2.2f, 4.6f, 0.2f, 0.36f, 34, stretched: true);
            });

            // 7. Hit / Muzzle Burst (핑크/크림슨 고대비 임팩트)
            set.HitBurst = CreateFxPrefab("FX_ILoveYou_HitBurst", root =>
            {
                var mStar = MakeMat(shader, "Mat_ILoveYou_Hit_Star", 17, pinkHot, 1.3f, 5.2f);
                var mBloom = MakeMat(shader, "Mat_ILoveYou_Hit_Bloom", 13, new Color(0.95f, 0.1f, 0.38f, 0.45f), 1.1f, 11.4f);
                var mStreak = MakeMat(shader, "Mat_ILoveYou_Hit_Streak", 19, crimsonHot, 1.25f, 19.7f);
                var mShard = MakeMat(shader, "Mat_ILoveYou_Hit_Shards", 3, magentaGlitch, 1.2f, 27.1f);

                AddExpandingBurst(root, "HitPixelFlash", mStar, 0.75f, 1.2f, 0.18f, 36, new Color(1f, 1f, 1f, 1f));
                AddExpandingBurst(root, "HitBloom", mBloom, 0.55f, 1.45f, 0.26f, 18, new Color(1f, 1f, 1f, 0.75f));
                AddRadialBurst(root, "HitRadialStreaks", mStreak, 10, 0.12f, 0.28f, 1.8f, 3.8f, 0.16f, 0.3f, 32, stretched: true);
                AddRadialBurst(root, "HitPixelShrapnel", mShard, 12, 0.11f, 0.24f, 1.1f, 2.9f, 0.22f, 0.42f, 26, stretched: false);
            });

            // 8. Heart Bullet (하트 탄환 고대비 핑크/크림슨 오라 + 선명한 꼬리 트레일)
            set.HeartBullet = CreateFxPrefab("FX_ILoveYou_HeartBullet", root =>
            {
                var mOrb = MakeMat(shader, "Mat_ILoveYou_Heart_Orb", 25, pinkHot, 1.15f, 3.7f);
                var mTrail = MakeMat(shader, "Mat_ILoveYou_Heart_Trail", 23, crimsonHot, 1.2f, 16.4f, tileable: 1f);
                var mMotes = MakeMat(shader, "Mat_ILoveYou_Heart_Motes", 0, magentaGlitch, 1.2f, 24.6f);

                AddTrail(root, "HeartTrail", mTrail, 0.20f, 0.22f, 22, new Color(0.95f, 0.12f, 0.44f, 0.88f), new Color(0.85f, 0.04f, 0.32f, 0f));
                AddSingleLoop(root, "HeartGlowOrb", mOrb, 0.48f, 0f, 0.5f, 26, new Color(1f, 1f, 1f, 0.55f));
                AddTrailingParticles(root, "HeartSparks", mMotes, 0.07f, 0.16f, 0.18f, 0.34f, 18f, 0.3f, 28);
            });

            // 9. Bubble Warning (경고 팝업 + 느낌표 + 스캔라인)
            set.BubbleWarning = CreateFxPrefab("FX_ILoveYou_BubbleWarning", root =>
            {
                var mPopup = MakeMat(shader, "Mat_ILoveYou_Warn_Popup", 14, pinkHot, 1.15f, 6.6f);
                var mExcl = MakeMat(shader, "Mat_ILoveYou_Warn_Exclamation", 12, crimsonHot, 1.25f, 13.2f);
                var mScan = MakeMat(shader, "Mat_ILoveYou_Warn_Scanline", 3, crimsonHot, 1.15f, 20.5f);
                var mTear = MakeMat(shader, "Mat_ILoveYou_Warn_Tear", 15, magentaGlitch, 1.15f, 28.8f);

                AddSingleLoop(root, "CorruptedPopup", mPopup, 1.45f, 0f, 0.7f, 18, new Color(1f, 1f, 1f, 0.72f));
                AddSingleLoop(root, "FloatingExclamation", mExcl, 0.46f, 0f, 0.45f, 30, new Color(1f, 1f, 1f, 0.98f), localOffset: new Vector3(0f, 0.55f, 0f));
                AddAmbientScatter(root, "ErrorScanline", mScan, 0.22f, 0.48f, 0.18f, 0.35f, 0.75f, 12f, 0.2f, 24, ringOnly: true);
                AddAmbientScatter(root, "PopupPixelTear", mTear, 0.14f, 0.32f, 0.2f, 0.38f, 0.7f, 10f, 0.32f, 22, ringOnly: true);
            });

            // 10. Bubble Explosion (핑크/마젠타/시안 고대비 크래시 폭발)
            set.BubbleExplosion = CreateFxPrefab("FX_ILoveYou_BubbleExplosion", root =>
            {
                var mFlash = MakeMat(shader, "Mat_ILoveYou_Explode_Star", 17, pinkHot, 1.35f, 4.9f);
                var mBloom = MakeMat(shader, "Mat_ILoveYou_Explode_Bloom", 13, new Color(0.92f, 0.08f, 0.32f, 0.52f), 1.1f, 11.1f);
                var mWave = MakeMat(shader, "Mat_ILoveYou_Explode_Wave", 8, crimsonHot, 1.25f, 18.3f);
                var mStreak = MakeMat(shader, "Mat_ILoveYou_Explode_Streaks", 19, pinkHot, 1.25f, 24.4f);
                var mMagShard = MakeMat(shader, "Mat_ILoveYou_Explode_MagentaShards", 15, magentaGlitch, 1.2f, 30.2f);
                var mCyanShard = MakeMat(shader, "Mat_ILoveYou_Explode_CyanShards", 15, cyanParry, 1.2f, 36.7f);
                var mBinary = MakeMat(shader, "Mat_ILoveYou_Explode_Binary", 4, crimsonHot, 1.15f, 41.5f);
                var mTear = MakeMat(shader, "Mat_ILoveYou_Explode_ScreenTear", 3, crimsonHot, 1.2f, 47.9f);

                AddExpandingBurst(root, "PixelStarFlash", mFlash, 1.0f, 1.75f, 0.22f, 38, new Color(1f, 1f, 1f, 1f));
                AddExpandingBurst(root, "ColoredBloom", mBloom, 0.85f, 2.45f, 0.38f, 16, new Color(1f, 1f, 1f, 0.78f));
                AddExpandingBurst(root, "PixelSectorWave", mWave, 0.4f, 2.4f, 0.36f, 28, new Color(1f, 1f, 1f, 0.95f));
                AddRadialBurst(root, "LuminousRadialStreaks", mStreak, 16, 0.16f, 0.34f, 2.4f, 5.2f, 0.2f, 0.38f, 34, stretched: true);
                AddRadialBurst(root, "MagentaDataShards", mMagShard, 12, 0.16f, 0.32f, 1.4f, 3.6f, 0.28f, 0.52f, 26, stretched: false);
                AddRadialBurst(root, "CyanDataShards", mCyanShard, 10, 0.14f, 0.28f, 1.5f, 3.9f, 0.25f, 0.48f, 24, stretched: false);
                AddRadialBurst(root, "FlyingBinary", mBinary, 14, 0.12f, 0.24f, 1.1f, 3.0f, 0.32f, 0.58f, 22, stretched: false);
                AddRadialBurst(root, "ScreenTearBars", mTear, 8, 0.24f, 0.54f, 0.8f, 2.4f, 0.18f, 0.34f, 30, stretched: false);
            });

            // 11. Red Bubble Rush Trail (고대비 크림슨 3중 돌진 트레일)
            set.RushTrail = CreateFxPrefab("FX_ILoveYou_RushTrail", root =>
            {
                var mWhite = MakeMat(shader, "Mat_ILoveYou_Rush_WhiteFilament", 22, whiteHot, 1.2f, 3.1f, tileable: 1f);
                var mFlow = MakeMat(shader, "Mat_ILoveYou_Rush_FlowCrimson", 23, crimsonHot, 1.25f, 9.4f, tileable: 1f);
                var mAfter = MakeMat(shader, "Mat_ILoveYou_Rush_Afterglow", 20, magentaGlitch, 1.1f, 15.8f, tileable: 1f);
                var mJets = MakeMat(shader, "Mat_ILoveYou_Rush_SparkJets", 19, crimsonHot, 1.25f, 22.3f);
                var mWisps = MakeMat(shader, "Mat_ILoveYou_Rush_Wisps", 15, pinkHot, 1.15f, 29.1f);
                var mMotes = MakeMat(shader, "Mat_ILoveYou_Rush_Motes", 0, crimsonHot, 1.2f, 35.7f);

                AddTrail(root, "Trail_WhiteHotFilament", mWhite, 0.16f, 0.2f, 32, new Color(1f, 0.92f, 0.94f, 0.95f), new Color(0.95f, 0.1f, 0.28f, 0f));
                AddTrail(root, "Trail_FlowingEnergy", mFlow, 0.26f, 0.48f, 24, new Color(0.92f, 0.08f, 0.26f, 0.92f), new Color(0.75f, 0.02f, 0.18f, 0f));
                AddTrail(root, "Trail_DiffusedAfterglow", mAfter, 0.38f, 0.78f, 16, new Color(0.75f, 0.05f, 0.36f, 0.62f), new Color(0.45f, 0.02f, 0.2f, 0f));
                AddTrailingParticles(root, "ForwardSparkJets", mJets, 0.14f, 0.32f, 0.18f, 0.35f, 28f, 1.4f, 28, stretched: true);
                AddTrailingParticles(root, "CurlingWisps", mWisps, 0.18f, 0.38f, 0.22f, 0.42f, 20f, 0.7f, 22);
                AddTrailingParticles(root, "LightMotes", mMotes, 0.09f, 0.2f, 0.24f, 0.48f, 24f, 0.6f, 26);
            });

            // 12. Chat Corruption Zone (단순 빨간 박스 없이 파티클 자체로 영역·경계·글리치를 선명히 표현)
            set.CorruptionZone = CreateFxPrefab("FX_ILoveYou_CorruptionZone", root =>
            {
                var mFrame = MakeMat(shader, "Mat_ILoveYou_Zone_Frame", 9, crimsonHot, 1.25f, 7.7f);
                var mNoise = MakeMat(shader, "Mat_ILoveYou_Zone_Noise", 10, new Color(0.92f, 0.08f, 0.28f, 0.72f), 1.12f, 14.3f);
                var mBloom = MakeMat(shader, "Mat_ILoveYou_Zone_Bloom", 13, new Color(0.92f, 0.06f, 0.24f, 0.34f), 1.0f, 5.1f);
                var mBin = MakeMat(shader, "Mat_ILoveYou_Zone_Binary", 4, pinkHot, 1.2f, 21.8f);
                var mScan = MakeMat(shader, "Mat_ILoveYou_Zone_Scan", 3, crimsonHot, 1.18f, 28.4f);

                AddSingleLoop(root, "ZoneAmbientFill", mBloom, 1.85f, 0f, 1.6f, 12, new Color(1f, 1f, 1f, 0.65f));
                AddSingleLoop(root, "CorruptedNoiseCloud", mNoise, 1.80f, 0f, 1.4f, 15, new Color(1f, 1f, 1f, 0.82f));
                AddSingleLoop(root, "BrokenZoneFrame", mFrame, 1.76f, 0f, 1.6f, 19, new Color(1f, 1f, 1f, 0.96f));
                AddAmbientScatter(root, "ZoneBinary", mBin, 0.11f, 0.2f, 0.6f, 1.1f, 0.85f, 12f, 0.16f, 22, ringOnly: false, randomRotation: false);
                AddAmbientScatter(root, "ZoneScanBars", mScan, 0.2f, 0.42f, 0.18f, 0.36f, 0.84f, 12f, 0.12f, 24, ringOnly: false, randomRotation: false);
            });

            return set;
        }

        private static void UpgradeBubblePrefab(FxSet fx)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BUBBLE_PREFAB) == null)
                return;

            Sprite bubbleNpc = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BUBBLE_NPC);
            Material noiseMat = AssetDatabase.LoadAssetAtPath<Material>(NOISE_MAT_PATH);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_HANGUL);

            var root = PrefabUtility.LoadPrefabContents(BUBBLE_PREFAB);
            try
            {
                var img = root.GetComponent<Image>();
                if (img != null)
                {
                    if (bubbleNpc != null)
                    {
                        img.sprite = bubbleNpc;
                        img.type = bubbleNpc.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                        img.pixelsPerUnitMultiplier = 0.5f;
                    }
                    // 원본 픽셀아트 말풍선 테두리와 꼬리가 선명하게 보이도록 밝은 감염 핑크 틴트 사용
                    img.color = new Color32(255, 184, 204, 255);
                }

                // 기존 사각형 테두리 제거 (실제 말풍선 꼬리/둥근 실루엣 보존)
                var oldBorder = root.transform.Find("GlitchBorder");
                if (oldBorder != null) Object.DestroyImmediate(oldBorder.gameObject);

                // 말풍선 실루엣(9-slice) 안쪽에만 마스킹되는 글리치 노이즈 오버레이
                var oldNoise = root.transform.Find("GlitchOverlay");
                if (oldNoise != null) Object.DestroyImmediate(oldNoise.gameObject);
                if (noiseMat != null)
                {
                    var noise = CreateUiChild(root.transform, "GlitchOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                        new Color(1f, 0.24f, 0.44f, 0.72f), bubbleNpc);
                    noise.material = noiseMat;
                    if (bubbleNpc != null && bubbleNpc.border != Vector4.zero)
                        noise.pixelsPerUnitMultiplier = 0.5f;
                    noise.transform.SetAsFirstSibling();
                }

                var label = root.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (label != null)
                {
                    if (font != null) label.font = font;
                    label.fontStyle = FontStyles.Normal;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 12f;
                    label.fontSizeMax = 18f;
                    label.color = new Color32(74, 6, 28, 255);
                    var lrt = label.rectTransform;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(22f, 8f);
                    lrt.offsetMax = new Vector2(-12f, -8f);
                    label.transform.SetAsLastSibling();
                }

                var bubbleComp = root.GetComponent<ILoveYouMessageBubble>();
                if (bubbleComp != null)
                {
                    var so = new SerializedObject(bubbleComp);
                    SetProp(so, "destroyFx", fx.HitBurst);
                    SetProp(so, "destroyFxScale", 0.45f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, BUBBLE_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeBossPrefab(FxSet fx)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BOSS_PREFAB) == null)
                return;

            Sprite mailSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_MAIL);
            Sprite bubbleNpcSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BUBBLE_NPC);
            Sprite bubblePlayerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_BUBBLE_PLAYER);
            Sprite shieldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_SHIELD);
            Material noiseMat = AssetDatabase.LoadAssetAtPath<Material>(NOISE_MAT_PATH);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_HANGUL);

            var root = PrefabUtility.LoadPrefabContents(BOSS_PREFAB);
            try
            {
                var rootRect = (RectTransform)root.transform;
                rootRect.sizeDelta = new Vector2(132f, 108f);

                // 루트 Image는 투명 처리하고 실제 외형은 VisualRoot에서 다층 렌더링 (부유·진동·펀치 지원)
                var rootImg = root.GetComponent<Image>();
                if (rootImg != null)
                    rootImg.color = new Color(1f, 1f, 1f, 0f);

                // 기존 VisualRoot 재생성 (멱등성 보장)
                var oldVisual = root.transform.Find("VisualRoot");
                if (oldVisual != null) Object.DestroyImmediate(oldVisual.gameObject);

                var visualGo = new GameObject("VisualRoot", typeof(RectTransform));
                visualGo.layer = root.layer;
                visualGo.transform.SetParent(root.transform, false);
                visualGo.transform.SetAsFirstSibling();
                var visualRt = (RectTransform)visualGo.transform;
                visualRt.anchorMin = Vector2.zero;
                visualRt.anchorMax = Vector2.one;
                visualRt.offsetMin = Vector2.zero;
                visualRt.offsetMax = Vector2.zero;

                // 1) OuterGlow 백플레이트
                var glowImg = CreateUiChild(visualGo.transform, "OuterGlow", Vector2.zero, Vector2.one, new Vector2(-12f, -12f), new Vector2(12f, 12f),
                    new Color(1f, 0.24f, 0.54f, 0.4f), null);

                // 2) 레트로 바이러스 창 프레임
                var frameBg = CreateUiChild(visualGo.transform, "VirusWindowFrame", Vector2.zero, Vector2.one, new Vector2(-2f, -2f), new Vector2(2f, 2f),
                    new Color32(42, 10, 28, 220), null);
                AddUiBorder(frameBg.transform, new Color(1f, 0.34f, 0.62f, 0.95f), 2.5f);

                // 상단 미니 타이틀 바
                var titleBar = CreateUiChild(frameBg.transform, "TitleBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(2.5f, -19f), new Vector2(-2.5f, -2.5f),
                    new Color32(198, 22, 72, 245), null);
                var badgeText = CreateTmpChild(titleBar.transform, "BadgeLabel", font, "ILOVEYOU.vbs", 11f, new Color32(255, 240, 246, 255));
                badgeText.fontStyle = FontStyles.Normal;

                // 3) 본체 메일 코어 아이콘 (가리지 않도록 중앙 넓게 배치)
                var bodyImg = CreateUiChild(visualGo.transform, "BodyCore", Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-18f, -24f),
                    new Color(1f, 0.58f, 0.76f, 1f), mailSprite);
                bodyImg.preserveAspect = true;

                // 4) 노이즈/글리치 오버레이
                Image noiseImg = null;
                if (noiseMat != null)
                    noiseImg = AddUiOverlay(visualGo.transform, "NoiseOverlay", new Color(1f, 0.45f, 0.7f, 0.55f), noiseMat, inset: 2f);

                // 5) 우측 하단 소형 표정/심볼 배지 (본체 아이콘을 가리지 않고 상태 표시: ♥ / >:[ / O_O;)
                var facePlate = CreateUiChild(visualGo.transform, "FacePlate", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 4f), new Vector2(-4f, 24f),
                    new Color32(34, 8, 24, 235), null);
                AddUiBorder(facePlate.transform, new Color(1f, 0.45f, 0.72f, 0.95f), 1.5f);
                var faceText = CreateTmpChild(facePlate.transform, "FaceLabel", font, "♥", 13f, new Color32(255, 236, 245, 255));
                faceText.fontStyle = FontStyles.Normal;

                // 기존 하단 Label은 깔끔하게 하단 배치
                var existingLabel = root.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (existingLabel != null)
                {
                    if (font != null) existingLabel.font = font;
                    existingLabel.text = "ILOVEYOU";
                    existingLabel.fontSize = 13f;
                    existingLabel.fontStyle = FontStyles.Normal;
                    existingLabel.color = new Color32(140, 24, 68, 255);
                    existingLabel.rectTransform.anchoredPosition = new Vector2(0f, -66f);
                }

                // Boss_ILOVEYOU.moodGraphic 및 독립 오염 쿨타임 연결
                var bossComp = root.GetComponent<Boss_ILOVEYOU>();
                if (bossComp != null)
                {
                    var soBoss = new SerializedObject(bossComp);
                    SetProp(soBoss, "moodGraphic", bodyImg);
                    SetProp(soBoss, "corruptionInitialDelay", 4.0f);
                    SetProp(soBoss, "corruptionMinCooldown", 5.5f);
                    SetProp(soBoss, "corruptionMaxCooldown", 8.5f);
                    soBoss.ApplyModifiedPropertiesWithoutUndo();
                }

                // ILoveYouBossVisual 컴포넌트 부착 및 바인딩
                var visualComp = root.GetComponent<ILoveYouBossVisual>();
                if (visualComp == null) visualComp = root.AddComponent<ILoveYouBossVisual>();
                var soVis = new SerializedObject(visualComp);
                SetProp(soVis, "boss", bossComp);
                SetProp(soVis, "visualRoot", visualRt);
                SetProp(soVis, "bodyGraphic", bodyImg);
                SetProp(soVis, "glowGraphic", glowImg);
                SetProp(soVis, "frameGraphic", titleBar);
                SetProp(soVis, "noiseOverlay", noiseImg);
                SetProp(soVis, "faceLabel", faceText);
                SetProp(soVis, "badgeLabel", badgeText);
                SetProp(soVis, "normalAuraFx", fx.BossAuraNormal);
                SetProp(soVis, "enragedAuraFx", fx.BossAuraEnraged);
                SetProp(soVis, "weakenedAuraFx", fx.BossAuraWeakened);
                SetProp(soVis, "hitBurstFx", fx.HitBurst);
                SetProp(soVis, "deathBurstFx", fx.BubbleExplosion);
                SetProp(soVis, "auraScale", 0.92f);
                SetProp(soVis, "hitScale", 0.55f);
                SetProp(soVis, "deathScale", 1.25f);
                soVis.ApplyModifiedPropertiesWithoutUndo();

                // 5개 패턴 컴포넌트 FX 및 스프라이트 바인딩
                var volley = root.GetComponent<LoveLetterVolleyPattern>();
                if (volley != null)
                {
                    var so = new SerializedObject(volley);
                    if (shieldSprite != null) SetProp(so, "parryWindowSprite", shieldSprite);
                    SetProp(so, "aimTime", 0.85f);
                    SetProp(so, "minShotSpeed", 760f);
                    SetProp(so, "maxShotSpeed", 1120f);
                    SetProp(so, "minShotGap", 0.08f);
                    SetProp(so, "maxShotGap", 0.34f);
                    SetProp(so, "letterTrailFx", fx.LetterProjectile);
                    SetProp(so, "reflectedTrailFx", fx.LetterReflected);
                    SetProp(so, "muzzleBurstFx", fx.HitBurst);
                    SetProp(so, "parryImpactFx", fx.ParryImpact);
                    SetProp(so, "hitImpactFx", fx.HitBurst);
                    SetProp(so, "bossReflectHitFx", fx.ParryImpact);
                    SetProp(so, "letterFxScale", 0.45f);
                    SetProp(so, "impactFxScale", 0.52f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var dup = root.GetComponent<InfectedMessageDuplicationPattern>();
                if (dup != null)
                {
                    var so = new SerializedObject(dup);
                    if (bubbleNpcSprite != null) SetProp(so, "bubbleNpcSprite", bubbleNpcSprite);
                    if (bubblePlayerSprite != null) SetProp(so, "bubblePlayerSprite", bubblePlayerSprite);
                    SetProp(so, "minBubbleCount", 11);
                    SetProp(so, "maxBubbleCount", 14);
                    SetProp(so, "heartSpeed", 500f);
                    SetProp(so, "warningTime", 3.15f);
                    SetProp(so, "warningFx", fx.BubbleWarning);
                    SetProp(so, "explodeFx", fx.BubbleExplosion);
                    SetProp(so, "heartTrailFx", fx.HeartBullet);
                    SetProp(so, "heartHitFx", fx.HitBurst);
                    SetProp(so, "warningFxScale", 0.52f);
                    SetProp(so, "explodeFxScale", 0.5f);
                    SetProp(so, "heartFxScale", 0.34f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var rush = root.GetComponent<RedBubbleRushPattern>();
                if (rush != null)
                {
                    var so = new SerializedObject(rush);
                    if (bubbleNpcSprite != null) SetProp(so, "bubbleNpcSprite", bubbleNpcSprite);
                    if (bubblePlayerSprite != null) SetProp(so, "bubblePlayerSprite", bubblePlayerSprite);
                    if (noiseMat != null) SetProp(so, "warningNoiseMaterial", noiseMat);
                    SetProp(so, "warningFx", fx.BubbleWarning);
                    SetProp(so, "rushTrailFx", fx.RushTrail);
                    SetProp(so, "hitImpactFx", fx.HitBurst);
                    SetProp(so, "warningFxScale", 0.65f);
                    SetProp(so, "rushTrailScale", 0.78f);
                    SetProp(so, "hitFxScale", 0.65f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var corrupt = root.GetComponent<ChatCorruptionPattern>();
                if (corrupt != null)
                {
                    var so = new SerializedObject(corrupt);
                    SetProp(so, "zoneWarningFx", fx.BubbleWarning);
                    SetProp(so, "zoneActiveFx", fx.CorruptionZone);
                    SetProp(so, "zoneActivateBurstFx", fx.HitBurst);
                    SetProp(so, "zoneFxScale", 1.0f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var flood = root.GetComponent<AutoSendFloodPattern>();
                if (flood != null)
                {
                    var so = new SerializedObject(flood);
                    if (bubbleNpcSprite != null) SetProp(so, "bubbleNpcSprite", bubbleNpcSprite);
                    if (bubblePlayerSprite != null) SetProp(so, "bubblePlayerSprite", bubblePlayerSprite);
                    if (noiseMat != null) SetProp(so, "previewNoiseMaterial", noiseMat);
                    SetProp(so, "minWaveCount", 2);
                    SetProp(so, "maxWaveCount", 7);
                    SetProp(so, "initialCharInterval", 0.075f);
                    SetProp(so, "waveInterval", 0.46f);
                    SetProp(so, "bubbleSpeed", 525f);
                    SetProp(so, "sendBurstFx", fx.HitBurst);
                    SetProp(so, "spawnBurstFx", fx.HitBurst);
                    SetProp(so, "burstFxScale", 0.42f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, BOSS_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureTestSceneFxRig(FxSet fx)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BOSS_TEST_SCENE) == null)
                return;

            Scene active = SceneManager.GetActiveScene();
            bool openedAdditively = false;
            Scene targetScene = active;

            if (active.path != BOSS_TEST_SCENE)
            {
                targetScene = EditorSceneManager.OpenScene(BOSS_TEST_SCENE, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            try
            {
                // 1) UIEffectCamera 배치
                UIEffectCamera fxCam = FindInScene<UIEffectCamera>(targetScene);
                if (fxCam == null)
                {
                    var go = new GameObject("UIEffectCamera");
                    SceneManager.MoveGameObjectToScene(go, targetScene);
                    fxCam = go.AddComponent<UIEffectCamera>();
                    var soCam = new SerializedObject(fxCam);
                    SetProp(soCam, "pixelsPerUnit", 100f);
                    SetProp(soCam, "sortingOrder", 20);
                    Shader overlay = Shader.Find(SHADER_EFFECT_OVERLAY);
                    if (overlay != null) SetProp(soCam, "overlayShader", overlay);
                    soCam.ApplyModifiedPropertiesWithoutUndo();
                }

                // 2) EffectPoolManager 배치 + 12종 프리워밍 등록
                EffectPoolManager pool = FindInScene<EffectPoolManager>(targetScene);
                if (pool == null)
                {
                    var go = new GameObject("EffectPoolManager");
                    SceneManager.MoveGameObjectToScene(go, targetScene);
                    pool = go.AddComponent<EffectPoolManager>();
                }

                var soPool = new SerializedObject(pool);
                var propArr = soPool.FindProperty("prewarmEffects");
                if (propArr != null && propArr.isArray)
                {
                    var list = new List<EffectPlayer>();
                    for (int i = 0; i < propArr.arraySize; i++)
                    {
                        var existing = propArr.GetArrayElementAtIndex(i).objectReferenceValue as EffectPlayer;
                        if (existing != null && !list.Contains(existing))
                            list.Add(existing);
                    }

                    foreach (var item in fx.All())
                    {
                        if (item != null && !list.Contains(item))
                            list.Add(item);
                    }

                    propArr.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++)
                        propArr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                    soPool.ApplyModifiedPropertiesWithoutUndo();
                }

                // 3) 까투리톡 실제 전투 공간 배치 및 ILoveYouBattleTest 연동
                SetupKkaturiTalkBattleTest(targetScene);

                EditorSceneManager.MarkSceneDirty(targetScene);
                EditorSceneManager.SaveScene(targetScene);
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(targetScene, true);
            }
        }

        private static void SetupKkaturiTalkBattleTest(Scene scene)
        {
            var battleTest = FindInScene<ILoveYouBattleTest>(scene);
            if (battleTest == null)
                return;

            var kkaturiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KKATURITALK_PREFAB);
            var overlayPrefab = AssetDatabase.LoadAssetAtPath<ILoveYouChatOverlay>(OVERLAY_PREFAB);
            if (kkaturiPrefab == null)
                return;

            var soTest = new SerializedObject(battleTest);
            var roundTemplateRt = soTest.FindProperty("roundTemplate")?.objectReferenceValue as RectTransform;
            Transform canvasTransform = battleTest.transform;

            // 전투와 까투리톡 창이 동일한 캔버스 좌표계(Screen Space - Overlay)에서 동작하도록 통일합니다.
            if (canvasTransform.TryGetComponent<Canvas>(out var rootCanvas))
            {
                rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                rootCanvas.worldCamera = null;
                rootCanvas.sortingOrder = 0;
            }

            // TestScene.unity의 CanvasScaler(1920x1080, ScaleWithScreenSize, MatchWidth)와 동일하게 맞춤
            if (canvasTransform.TryGetComponent<CanvasScaler>(out var scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0f;
            }

            // TestScene의 Virtaul OS / Windows(1440 x 1030, 하단 50px TaskBar 여백)와 동일한 크기·비율의 호스트 생성
            var hostTr = canvasTransform.Find("KKaturiTalk VirtualOS Host");
            RectTransform hostRt;
            if (hostTr == null)
            {
                var hostGo = new GameObject("KKaturiTalk VirtualOS Host", typeof(RectTransform));
                hostGo.layer = canvasTransform.gameObject.layer;
                hostGo.transform.SetParent(canvasTransform, false);
                hostRt = (RectTransform)hostGo.transform;
            }
            else
            {
                hostRt = (RectTransform)hostTr;
            }

            // 1920x1080 기준 4:3 Virtaul OS(1440x1080)에서 하단 TaskBar 50px를 제외한 1440x1030 영역
            hostRt.anchorMin = new Vector2(0.5f, 0.5f);
            hostRt.anchorMax = new Vector2(0.5f, 0.5f);
            hostRt.pivot = new Vector2(0.5f, 0.5f);
            hostRt.sizeDelta = new Vector2(1440f, 1030f);
            hostRt.anchoredPosition = new Vector2(0f, 25f);
            hostRt.localScale = Vector3.one;

            // 창 레이어(WindowLayer)와 전투 레이어(BattleLayer)를 완전히 분리해
            // 창 클릭/BringToFront 시에도 전투 오브젝트가 창 뒤로 가려지지 않도록 합니다.
            RectTransform windowLayerRt = EnsureStretchLayer(hostRt, "WindowLayer", canvasTransform.gameObject.layer);
            RectTransform battleLayerRt = EnsureStretchLayer(hostRt, "BattleLayer", canvasTransform.gameObject.layer);
            windowLayerRt.SetSiblingIndex(0);
            battleLayerRt.SetSiblingIndex(1);

            MainGgaturi chatWin = FindInScene<MainGgaturi>(scene);
            if (chatWin == null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(kkaturiPrefab, windowLayerRt);
                inst.name = "KKaturiTalk_Layout Edited - ILOVEYOU";
                chatWin = inst.GetComponent<MainGgaturi>();
            }
            else if (chatWin.transform.parent != windowLayerRt)
            {
                chatWin.transform.SetParent(windowLayerRt, false);
            }

            if (chatWin == null)
                return;

            // ForthStageSequence 종료 후 LockBattleWindow -> MaxWindow()와 동일한 1440x1030 최대화 상태
            var chatRt = (RectTransform)chatWin.transform;
            chatRt.anchorMin = Vector2.zero;
            chatRt.anchorMax = Vector2.one;
            chatRt.offsetMin = Vector2.zero;
            chatRt.offsetMax = Vector2.zero;
            chatRt.localScale = Vector3.one;

            // Round Template을 전투 전용 레이어(BattleLayer)에 배치해 항상 까투리톡 창 위에서 렌더링합니다.
            if (roundTemplateRt != null)
            {
                if (roundTemplateRt.parent != battleLayerRt)
                    roundTemplateRt.SetParent(battleLayerRt, false);
                roundTemplateRt.anchorMin = Vector2.zero;
                roundTemplateRt.anchorMax = Vector2.one;
                roundTemplateRt.offsetMin = Vector2.zero;
                roundTemplateRt.offsetMax = Vector2.zero;
                roundTemplateRt.localPosition = Vector3.zero;
                roundTemplateRt.localScale = Vector3.one;
                roundTemplateRt.SetAsLastSibling();

                // Player Stability / Boss Health HUD가 우측 상단 캐릭터 초상화(PortraitFrame)와 겹치지 않도록 좌·중앙 상단에 배치합니다.
                var stabilityRt = roundTemplateRt.Find("Player Stability") as RectTransform;
                if (stabilityRt != null)
                {
                    stabilityRt.anchorMin = new Vector2(0.22f, 1f);
                    stabilityRt.anchorMax = new Vector2(0.51f, 1f);
                    stabilityRt.pivot = new Vector2(0.5f, 1f);
                    stabilityRt.anchoredPosition = new Vector2(0f, -130f);
                    stabilityRt.sizeDelta = new Vector2(-12f, 56f);
                    stabilityRt.SetAsLastSibling();
                }

                var bossHpRt = roundTemplateRt.Find("Boss Health") as RectTransform;
                if (bossHpRt != null)
                {
                    bossHpRt.anchorMin = new Vector2(0.54f, 1f);
                    bossHpRt.anchorMax = new Vector2(0.84f, 1f);
                    bossHpRt.pivot = new Vector2(0.5f, 1f);
                    bossHpRt.anchoredPosition = new Vector2(0f, -130f);
                    bossHpRt.sizeDelta = new Vector2(-12f, 56f);
                    bossHpRt.SetAsLastSibling();
                }
            }

            // 기존 흰 배경 Chat Window의 배경만 어둡게 정리하고, 좌우로 삐져나오던 구 Chat Arena를 비활성화합니다.
            var legacyChatWin = canvasTransform.Find("Chat Window");
            if (legacyChatWin != null)
            {
                if (legacyChatWin.TryGetComponent<Image>(out var legacyBg))
                    legacyBg.color = new Color(0.06f, 0.05f, 0.09f, 1f);

                var legacyArena = legacyChatWin.Find("Chat Arena");
                if (legacyArena != null)
                    legacyArena.gameObject.SetActive(false);

                // 호스트를 Chat Window 바로 위로 배치하되, Result Panel과 Controls/HUD는 최상단에 유지
                hostRt.SetSiblingIndex(legacyChatWin.GetSiblingIndex() + 1);

                var controls = (legacyChatWin.Find("Controls") ?? canvasTransform.Find("Controls")) as RectTransform;
                if (controls != null)
                {
                    controls.SetParent(canvasTransform, false);
                    controls.anchorMin = new Vector2(0f, 0f);
                    controls.anchorMax = new Vector2(1f, 0f);
                    controls.pivot = new Vector2(0.5f, 0f);
                    controls.anchoredPosition = Vector2.zero;
                    controls.sizeDelta = new Vector2(0f, 50f);
                }

                var titleBar = legacyChatWin.Find("Title Bar") as RectTransform;
                if (titleBar != null)
                    titleBar.gameObject.SetActive(false);
            }

            var resultPanel = soTest.FindProperty("resultPanel")?.objectReferenceValue as GameObject;
            if (resultPanel != null)
            {
                resultPanel.transform.SetParent(canvasTransform, false);
                resultPanel.transform.SetAsLastSibling();
                // Result Panel이 UIEffectCamera(sortingOrder=20) 및 Player(sortingOrder=1) 위에서 가려지지 않도록 오버라이드 정렬합니다.
                var resultCanvas = resultPanel.GetComponent<Canvas>();
                if (resultCanvas == null)
                    resultCanvas = resultPanel.AddComponent<Canvas>();
                resultCanvas.overrideSorting = true;
                resultCanvas.sortingOrder = 30;
                if (resultPanel.GetComponent<GraphicRaycaster>() == null)
                    resultPanel.AddComponent<GraphicRaycaster>();
            }

            var patternText = soTest.FindProperty("patternLabel")?.objectReferenceValue as TMP_Text;
            if (patternText != null)
            {
                var pRt = patternText.rectTransform;
                pRt.SetParent(canvasTransform, false);
                pRt.anchorMin = new Vector2(0f, 1f);
                pRt.anchorMax = new Vector2(0f, 1f);
                pRt.pivot = new Vector2(0f, 1f);
                pRt.anchoredPosition = new Vector2(14f, -14f);
                pRt.sizeDelta = new Vector2(216f, 64f);
                patternText.alignment = TextAlignmentOptions.TopLeft;
                patternText.color = new Color32(255, 220, 236, 255);
            }

            // 테스트 씬에서는 ForthStageSequence가 자동 시퀀스로 충돌하지 않도록 비활성화
            if (chatWin.TryGetComponent<ForthStageSequence>(out var seq))
                seq.enabled = false;

            var conversationCg = chatWin.transform.Find("ChatPanel")?.GetComponent<CanvasGroup>();
            var historyCg = chatWin.transform.Find("HistoryPanel")?.GetComponent<CanvasGroup>();
            var battleRangeBox = chatWin.transform.Find("ChatPanel/ChatSurface/Battle Range")?.GetComponent<BoxCollider2D>();

            SetProp(soTest, "chatWindow", chatWin);
            if (conversationCg != null) SetProp(soTest, "conversation", conversationCg);
            if (historyCg != null) SetProp(soTest, "history", historyCg);
            if (overlayPrefab != null) SetProp(soTest, "chatOverlayPrefab", overlayPrefab);
            if (battleRangeBox != null) SetProp(soTest, "battleRange", battleRangeBox);
            soTest.ApplyModifiedPropertiesWithoutUndo();

            // Round Template 내부 Player의 _moveRange를 까투리톡 Battle Range로 연결
            if (roundTemplateRt != null && battleRangeBox != null)
            {
                var player = roundTemplateRt.GetComponentInChildren<PlayerAgent>(true);
                if (player != null)
                {
                    var soPlayer = new SerializedObject(player);
                    var moveRangeProp = soPlayer.FindProperty("_moveRange");
                    if (moveRangeProp != null && moveRangeProp.isArray)
                    {
                        moveRangeProp.arraySize = 1;
                        moveRangeProp.GetArrayElementAtIndex(0).objectReferenceValue = battleRangeBox;
                        soPlayer.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        private static RectTransform EnsureStretchLayer(Transform parent, string name, int layer)
        {
            var found = parent.Find(name) as RectTransform;
            if (found == null)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.layer = layer;
                go.transform.SetParent(parent, false);
                found = (RectTransform)go.transform;
            }

            found.anchorMin = Vector2.zero;
            found.anchorMax = Vector2.one;
            found.offsetMin = Vector2.zero;
            found.offsetMax = Vector2.zero;
            found.localPosition = Vector3.zero;
            found.localRotation = Quaternion.identity;
            found.localScale = Vector3.one;
            return found;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }

            return null;
        }

        // ----------------- 파티클 프리팹/머티리얼 생성 유틸 -----------------

        private static Material MakeMat(Shader shader, string name, float mode, Color tint, float emission, float seed, float tileable = 0f)
        {
            string path = $"{MAT_DIR}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Mode", mode);
            mat.SetColor("_Tint", tint);
            mat.SetFloat("_Emission", emission);
            mat.SetFloat("_Seed", seed);
            mat.SetFloat("_Clock", -1f);
            mat.SetFloat("_Tileable", tileable);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static EffectPlayer CreateFxPrefab(string name, System.Action<GameObject> build)
        {
            string path = $"{FX_DIR}/{name}.prefab";
            var root = new GameObject(name);
            root.AddComponent<EffectPlayer>();
            build(root);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<EffectPlayer>();
        }

        private static ParticleSystem CreateBasePs(GameObject parent, string name, Material mat, int sortingOrder, bool loop, float duration, Vector3 localOffset = default)
        {
            var go = new GameObject("ParticleSystem_" + name, typeof(ParticleSystem));
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localOffset;
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = duration;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.maxParticles = 64;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerName = SORTING_LAYER;
            renderer.sortingOrder = sortingOrder;

            return ps;
        }

        private static void AddSingleLoop(GameObject parent, string name, Material mat, float size, float angularSpeed, float lifetime, int order, Color color, Vector3 localOffset = default)
        {
            var ps = CreateBasePs(parent, name, mat, order, loop: true, duration: lifetime, localOffset: localOffset);
            var main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 3;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            if (Mathf.Abs(angularSpeed) > 0.001f)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = angularSpeed;
            }

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0.65f, 1f) });
            col.color = grad;
        }

        private static void AddAmbientScatter(GameObject parent, string name, Material mat, float minSize, float maxSize, float minLife, float maxLife, float radius, float rate, float speed, int order, bool ringOnly = false, bool randomRotation = true)
        {
            var ps = CreateBasePs(parent, name, mat, order, loop: true, duration: 2f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startRotation = randomRotation ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : 0f;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = ringOnly ? 0.22f : 1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
        }

        private static void AddTrailingParticles(GameObject parent, string name, Material mat, float minSize, float maxSize, float minLife, float maxLife, float rate, float speed, int order, bool stretched = false)
        {
            var ps = CreateBasePs(parent, name, mat, order, loop: true, duration: 1f);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.14f;

            if (stretched)
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 1.6f;
                r.velocityScale = 0.35f;
            }

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
        }

        private static void AddTrail(GameObject parent, string name, Material mat, float time, float width, int order, Color startColor, Color endColor)
        {
            var go = new GameObject(name, typeof(TrailRenderer));
            go.transform.SetParent(parent.transform, false);
            var tr = go.GetComponent<TrailRenderer>();
            tr.sharedMaterial = mat;
            tr.time = time;
            tr.widthMultiplier = width;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.minVertexDistance = 0.03f;
            tr.sortingLayerName = SORTING_LAYER;
            tr.sortingOrder = order;
            tr.autodestruct = false;
            tr.emitting = false;
            tr.textureMode = LineTextureMode.Tile;

            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new[] { new GradientAlphaKey(startColor.a, 0f), new GradientAlphaKey(endColor.a, 1f) });
            tr.colorGradient = grad;
        }

        private static void AddExpandingBurst(GameObject parent, string name, Material mat, float startSize, float endSize, float life, int order, Color color)
        {
            var ps = CreateBasePs(parent, name, mat, order, loop: false, duration: life + 0.05f);
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = endSize;
            main.startColor = color;
            main.maxParticles = 2;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            float ratio = Mathf.Clamp(startSize / Mathf.Max(0.01f, endSize), 0.05f, 1f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, ratio),
                new Keyframe(0.35f, 0.92f),
                new Keyframe(1f, 1f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
        }

        private static void AddRadialBurst(GameObject parent, string name, Material mat, int count, float minSize, float maxSize, float minSpeed, float maxSpeed, float minLife, float maxLife, int order, bool stretched)
        {
            var ps = CreateBasePs(parent, name, mat, order, loop: false, duration: maxLife + 0.05f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = count + 4;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;

            if (stretched)
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 1.8f;
                r.velocityScale = 0.25f;
            }

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.dampen = 0.18f;
            limitVel.limit = 0.35f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
        }

        // ----------------- UI / SerializedProperty 헬퍼 -----------------

        private static Image AddUiOverlay(Transform parent, string name, Color color, Material material, float inset = 0f)
        {
            var img = CreateUiChild(parent, name, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset), color, null);
            img.material = material;
            return img;
        }

        private static void AddUiBorder(Transform parent, Color color, float thickness)
        {
            CreateUiChild(parent, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, color, null);
            CreateUiChild(parent, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color, null);
            CreateUiChild(parent, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color, null);
            CreateUiChild(parent, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, color, null);
        }

        private static Image CreateUiChild(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI CreateTmpChild(Transform parent, string name, TMP_FontAsset font, string text, float fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetProp(SerializedObject so, string name, Object value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void SetProp(SerializedObject so, string name, float value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.floatValue = value;
        }

        private static void SetProp(SerializedObject so, string name, int value)
        {
            var prop = so.FindProperty(name);
            if (prop != null) prop.intValue = value;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
