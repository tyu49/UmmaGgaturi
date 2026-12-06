#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TYU.Script.Editor
{
    /// <summary>
    /// R2/R3에 필요한 34종의 프로시저럴 44.1kHz 16-bit PCM 모노 WAV 효과음을 생성하고
    /// AudioImporter(DecompressOnLoad, ForceToMono, PreloadAudioData, Normalize=false)를 자동 적용합니다.
    /// </summary>
    public static class ProceduralSfxAssetGenerator
    {
        private const string OutputDir = "Assets/_UmmaGgaturi_Resourse/Sound/_SFX/Generated";
        private const int SampleRate = 44100;
        private const int FadeSamples = 221; // ~5ms (44100 * 0.005)
        private const float PeakStandard = 0.70f;     // -3 dBFS
        private const float PeakRapidOrLoop = 0.50f;  // -6 dBFS

        private readonly struct SfxSpec
        {
            public readonly string FileName;
            public readonly float TargetPeak;
            public readonly bool IsSeamlessLoop;
            public readonly Func<float[]> Synthesize;

            public SfxSpec(string fileName, float targetPeak, bool isSeamlessLoop, Func<float[]> synthesize)
            {
                FileName = fileName;
                TargetPeak = targetPeak;
                IsSeamlessLoop = isSeamlessLoop;
                Synthesize = synthesize;
            }
        }

        [MenuItem("TYU/Audio/Generate Procedural SFX")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(OutputDir);

            SfxSpec[] specs = BuildSpecs();
            var generatedPaths = new List<string>(specs.Length);

            try
            {
                AssetDatabase.StartAssetEditing();

                for (int i = 0; i < specs.Length; i++)
                {
                    SfxSpec spec = specs[i];
                    float[] samples = spec.Synthesize();
                    FinalizeBuffer(samples, spec.TargetPeak, spec.IsSeamlessLoop);

                    string assetPath = $"{OutputDir}/{spec.FileName}";
                    WriteMono16BitWav(assetPath, samples);
                    generatedPaths.Add(assetPath);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            int configuredCount = 0;
            for (int i = 0; i < generatedPaths.Count; i++)
            {
                if (ConfigureAudioImporter(generatedPaths[i]))
                    configuredCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ProceduralSfxAssetGenerator] {generatedPaths.Count}개 WAV 생성 및 {configuredCount}개 AudioImporter 설정 완료 -> {OutputDir}");
        }

        private static SfxSpec[] BuildSpecs()
        {
            return new[]
            {
                // R2 (7종)
                new SfxSpec("SFX_Fear_Stinger.wav", PeakStandard, false, CreateFearStinger),
                new SfxSpec("SFX_Attack_Default.wav", PeakStandard, false, CreateAttackDefault),
                new SfxSpec("SFX_PlayerHit.wav", PeakStandard, false, CreatePlayerHit),
                new SfxSpec("SFX_Danger_Loop.wav", PeakRapidOrLoop, true, CreateDangerLoop),
                new SfxSpec("SFX_Dash.wav", PeakStandard, false, CreateDash),
                new SfxSpec("SFX_Heal.wav", PeakStandard, false, CreateHeal),
                new SfxSpec("SFX_DebuffClear.wav", PeakStandard, false, CreateDebuffClear),

                // R3 무기 (6종)
                new SfxSpec("SFX_Weapon_ClonePlace.wav", PeakStandard, false, CreateWeaponClonePlace),
                new SfxSpec("SFX_Weapon_CloneShot.wav", PeakRapidOrLoop, false, CreateWeaponCloneShot),
                new SfxSpec("SFX_Weapon_FirewallDeploy.wav", PeakStandard, false, CreateWeaponFirewallDeploy),
                new SfxSpec("SFX_Weapon_FirewallBlock.wav", PeakStandard, false, CreateWeaponFirewallBlock),
                new SfxSpec("SFX_Weapon_Beam.wav", PeakStandard, false, CreateWeaponBeam),
                new SfxSpec("SFX_Weapon_Spray.wav", PeakStandard, false, CreateWeaponSpray),

                // R3 UI / 공통 (2종)
                new SfxSpec("SFX_Chat_Send.wav", PeakStandard, false, CreateChatSend),
                new SfxSpec("SFX_Chat_Receive.wav", PeakStandard, false, CreateChatReceive),

                // R3 MEMEZ (5종)
                new SfxSpec("SFX_Memez_Teleport.wav", PeakStandard, false, CreateMemezTeleport),
                new SfxSpec("SFX_Glitch_Short.wav", PeakStandard, false, CreateGlitchShort),
                new SfxSpec("SFX_Memez_ScreenGlitch.wav", PeakStandard, false, CreateMemezScreenGlitch),
                new SfxSpec("SFX_Boss_Summon.wav", PeakStandard, false, CreateBossSummon),
                new SfxSpec("SFX_Window_Drift.wav", PeakStandard, false, CreateWindowDrift),

                // R3 Bonzi (5종)
                new SfxSpec("SFX_Bonzi_Jump.wav", PeakStandard, false, CreateBonziJump),
                new SfxSpec("SFX_Bonzi_Land.wav", PeakStandard, false, CreateBonziLand),
                new SfxSpec("SFX_Banana_Throw.wav", PeakStandard, false, CreateBananaThrow),
                new SfxSpec("SFX_Hey_Warn.wav", PeakStandard, false, CreateHeyWarn),
                new SfxSpec("SFX_Hey_Shockwave.wav", PeakStandard, false, CreateHeyShockwave),

                // R3 ILOVEYOU / 클리어 (9종)
                new SfxSpec("SFX_LoveLetter_Aim.wav", PeakStandard, false, CreateLoveLetterAim),
                new SfxSpec("SFX_LoveLetter_Fire.wav", PeakStandard, false, CreateLoveLetterFire),
                new SfxSpec("SFX_Bubble_Rush.wav", PeakStandard, false, CreateBubbleRush),
                new SfxSpec("SFX_Corruption_Activate.wav", PeakStandard, false, CreateCorruptionActivate),
                new SfxSpec("SFX_Bubble_Pop.wav", PeakStandard, false, CreateBubblePop),
                new SfxSpec("SFX_Typing_Tick.wav", PeakRapidOrLoop, false, CreateTypingTick),
                new SfxSpec("SFX_Clone_Corrupt.wav", PeakStandard, false, CreateCloneCorrupt),
                new SfxSpec("SFX_Enemy_Shot.wav", PeakRapidOrLoop, false, CreateEnemyShot),
                new SfxSpec("SFX_Stage_Clear.wav", PeakStandard, false, CreateStageClear)
            };
        }

        #region R2 Recipes (7)

        // 0.95s 저역 불길한 공포 스팅거 + 디지털 글리치 버스트
        private static float[] CreateFearStinger()
        {
            float duration = 0.95f;
            int n = ToSamples(duration);
            float[] buf = new float[n];
            var rng = new System.Random(1001);

            float p1 = 0f, p2 = 0f, pSub = 0f, lfoPhase = 0f;
            float lp = 0f;
            float heldNoise = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;

                // 불협화 트라이톤 스웰 (73.4Hz D2 + 103.8Hz Ab2 + 서브 하강)
                float swell = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.15f))), 0.7f);
                lfoPhase += TwoPi * 7.5f / SampleRate;
                float vib = 1f + 0.018f * Mathf.Sin(lfoPhase) * u;

                float f1 = Mathf.Lerp(68f, 92f, u) * vib;
                float f2 = f1 * 1.414f; // 트라이톤
                pSub += TwoPi * (f1 * 0.5f) / SampleRate;
                p1 += TwoPi * f1 / SampleRate;
                p2 += TwoPi * f2 / SampleRate;

                float drone = OscSine(pSub) * 0.55f + OscSaw(p1) * 0.30f + OscSaw(p2) * 0.25f;
                lp = LowPass(lp, drone, 0.06f + u * 0.14f);

                // 중간~후반 디지털 글리치 지직거림
                if (i % 14 == 0)
                    heldNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float glitchGate = (u > 0.22f && u < 0.78f && Mathf.Sin(t * 58f) > 0.35f) ? 0.28f : 0.05f;

                float env = swell * (1f - SmoothStep(0.76f, 1f, u));
                buf[i] = (lp * 0.85f + heldNoise * glitchGate * u) * env;
            }
            return buf;
        }

        // 0.14s 기본 아케이드 펄스 공격음
        private static float[] CreateAttackDefault()
        {
            int n = ToSamples(0.14f);
            float[] buf = new float[n];
            var rng = new System.Random(1002);
            float phase = 0f, subPhase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(560f, 145f, Mathf.Pow(u, 0.55f));
                phase += TwoPi * freq / SampleRate;
                subPhase += TwoPi * (freq * 0.5f) / SampleRate;

                float body = OscSquare(phase, 0.35f) * 0.45f + OscTriangle(subPhase) * 0.45f;
                float transient = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 140f) * 0.35f;
                float env = Mathf.Exp(-t * 20f) * (1f - SmoothStep(0.82f, 1f, u));
                buf[i] = (body + transient) * env;
            }
            return buf;
        }

        // 0.22s 플레이어 피격: 저역 임팩트 + 디지털 크런치
        private static float[] CreatePlayerHit()
        {
            int n = ToSamples(0.22f);
            float[] buf = new float[n];
            var rng = new System.Random(1003);
            float phase = 0f;
            float held = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;

                float freq = Mathf.Lerp(190f, 46f, Mathf.Pow(u, 0.45f));
                phase += TwoPi * freq / SampleRate;
                float thump = OscSine(phase) * Mathf.Exp(-t * 16f) * 0.75f;

                // 비트크러쉬 느낌의 노이즈
                if (i % 10 == 0)
                    held = (float)(rng.NextDouble() * 2.0 - 1.0);
                float crunch = Quantize(held * 0.6f + OscSquare(phase * 1.9f, 0.5f) * 0.3f, 6) * Mathf.Exp(-t * 24f);

                float env = 1f - SmoothStep(0.80f, 1f, u);
                buf[i] = (thump + crunch * 0.55f) * env;
            }
            return buf;
        }

        // 0.90s 이음새 없는 저체력 경고 심박 루프 (정수 주기 + 0 경계)
        private static float[] CreateDangerLoop()
        {
            // 0.90s = 39690 samples
            float duration = 0.90f;
            int n = ToSamples(duration);
            float[] buf = new float[n];

            // 1차 심박 (lub: 0.04s ~ 0.19s), 2차 심박 (dub: 0.23s ~ 0.41s), 미세 알람 핑 (0.04s ~ 0.16s)
            // 나머지 구간(0.41s ~ 0.90s)과 시작 0.04s는 0.0 -> 루프 경계 완벽한 zero-crossing
            AddIntegerPulse(buf, 0.04f, 0.15f, 60f, 0.85f, isSquareBlend: false);
            AddIntegerPulse(buf, 0.23f, 0.18f, 80f, 1.00f, isSquareBlend: false);
            AddIntegerPulse(buf, 0.04f, 0.10f, 660f, 0.18f, isSquareBlend: true);

            return buf;
        }

        private static void AddIntegerPulse(float[] buf, float startSec, float durSec, float freqHz, float amp, bool isSquareBlend)
        {
            int start = ToSamples(startSec);
            int len = ToSamples(durSec);
            // 정수 주기가 되도록 길이 보정
            float cycles = Mathf.Max(1f, Mathf.Round(freqHz * durSec));
            float exactFreq = cycles / durSec;

            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float u = (float)i / len;
                float env = Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)); // 시작/끝 정확히 0
                env = Mathf.Pow(env, 0.7f);
                float phase = TwoPi * exactFreq * ((float)i / SampleRate);
                float wave = isSquareBlend
                    ? (Mathf.Sin(phase) * 0.7f + OscTriangle(phase) * 0.3f)
                    : (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f);
                buf[start + i] += wave * env * amp;
            }
        }

        // 0.18s 대시 후쉬 (밴드패스 노이즈 스위프)
        private static float[] CreateDash()
        {
            int n = ToSamples(0.18f);
            float[] buf = new float[n];
            var rng = new System.Random(1005);
            float lp = 0f, hpPrevIn = 0f, hpPrevOut = 0f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // 중심 대역이 위로 훑고 내려가는 바람 소리
                float cutoff = Mathf.Lerp(0.06f, 0.42f, Mathf.Sin(Mathf.PI * u));
                lp = LowPass(lp, white, cutoff);
                float hp = HighPass(lp, ref hpPrevIn, ref hpPrevOut, 0.94f);

                phase += TwoPi * Mathf.Lerp(260f, 520f, u) / SampleRate;
                float airyTone = OscSine(phase) * 0.22f * Mathf.Sin(Mathf.PI * u);
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.65f));
                buf[i] = (hp * 0.9f + airyTone) * env;
            }
            return buf;
        }

        // 0.34s 밝은 3음 상승 아르페지오 힐링
        private static float[] CreateHeal()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            return SynthesizeArpeggio(notes, 0.065f, 0.34f, triangleMix: 0.35f, shimmer: true);
        }

        // 0.28s 맑은 2음 디버프 해제 차임
        private static float[] CreateDebuffClear()
        {
            float[] notes = { 783.99f, 1174.66f }; // G5 -> D6
            return SynthesizeArpeggio(notes, 0.085f, 0.28f, triangleMix: 0.25f, shimmer: true);
        }

        #endregion

        #region R3 Weapons (6)

        // 0.22s 클론 설치: 홀로그램 상향 차임 + 픽셀 락인
        private static float[] CreateWeaponClonePlace()
        {
            int n = ToSamples(0.22f);
            float[] buf = new float[n];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = u < 0.45f ? Mathf.Lerp(330f, 660f, u / 0.45f) : 880f;
                p1 += TwoPi * freq / SampleRate;
                p2 += TwoPi * (freq * 1.5f) / SampleRate;

                float synth = OscSquare(p1, 0.25f) * 0.35f + OscSine(p2) * 0.45f;
                float env = (u < 0.08f ? u / 0.08f : Mathf.Exp(-(t - 0.018f) * 14f));
                buf[i] = synth * env;
            }
            return buf;
        }

        // 0.10s 클론 자동 사격: 가볍고 맑은 미니 펄스 샷 (연타용 -6dBFS)
        private static float[] CreateWeaponCloneShot()
        {
            int n = ToSamples(0.10f);
            float[] buf = new float[n];
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(1180f, 420f, Mathf.Pow(u, 0.5f));
                phase += TwoPi * freq / SampleRate;

                float wave = OscTriangle(phase) * 0.65f + OscSquare(phase, 0.25f) * 0.25f;
                float env = Mathf.Exp(-t * 34f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = wave * env;
            }
            return buf;
        }

        // 0.28s 방화벽 전개: 묵직한 쉴드 상승 + 금속성 락인
        private static float[] CreateWeaponFirewallDeploy()
        {
            int n = ToSamples(0.28f);
            float[] buf = new float[n];
            float pLow = 0f, pChordA = 0f, pChordB = 0f;
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;

                float lowFreq = Mathf.Lerp(95f, 210f, Mathf.Sin(u * Mathf.PI * 0.5f));
                pLow += TwoPi * lowFreq / SampleRate;
                pChordA += TwoPi * 440f / SampleRate;
                pChordB += TwoPi * 660f / SampleRate;

                float baseWave = OscSaw(pLow) * 0.55f + OscSine(pLow * 0.5f) * 0.35f;
                lp = LowPass(lp, baseWave, 0.15f + 0.25f * (1f - u));

                float lockClick = (u > 0.25f ? (OscSquare(pChordA, 0.5f) * 0.25f + OscSine(pChordB) * 0.35f) * Mathf.Exp(-(t - 0.07f) * 16f) : 0f);
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.1f)) * 0.85f + 0.15f * Mathf.Exp(-t * 10f);
                buf[i] = (lp * 0.75f + lockClick) * env * (1f - SmoothStep(0.84f, 1f, u));
            }
            return buf;
        }

        // 0.12s 방화벽 탄환 차단: 에너지 핑 + 튕김
        private static float[] CreateWeaponFirewallBlock()
        {
            int n = ToSamples(0.12f);
            float[] buf = new float[n];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float f = Mathf.Lerp(1450f, 920f, u);
                p1 += TwoPi * f / SampleRate;
                p2 += TwoPi * (f * 1.48f) / SampleRate;

                float metallic = OscSine(p1) * 0.6f + OscTriangle(p2) * 0.4f;
                float env = Mathf.Exp(-t * 28f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = metallic * env;
            }
            return buf;
        }

        // 0.18s 빔 무기: 고에너지 레이저 자프(zap)
        private static float[] CreateWeaponBeam()
        {
            int n = ToSamples(0.18f);
            float[] buf = new float[n];
            float pCarrier = 0f, pMod = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(1850f, 320f, Mathf.Pow(u, 0.38f));
                pMod += TwoPi * (freq * 0.5f) / SampleRate;
                pCarrier += TwoPi * (freq + 240f * Mathf.Sin(pMod)) / SampleRate;

                float laser = OscSaw(pCarrier) * 0.45f + OscSine(pCarrier) * 0.45f;
                float env = Mathf.Exp(-t * 16f) * (1f - SmoothStep(0.82f, 1f, u));
                buf[i] = laser * env;
            }
            return buf;
        }

        // 0.13s 스프레이 무기: 산탄형 에어/노이즈 버스트 + 아케이드 팝
        private static float[] CreateWeaponSpray()
        {
            int n = ToSamples(0.13f);
            float[] buf = new float[n];
            var rng = new System.Random(1013);
            float lp = 0f, hpIn = 0f, hpOut = 0f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = LowPass(lp, noise, 0.36f);
                float crisp = HighPass(lp, ref hpIn, ref hpOut, 0.85f);

                phase += TwoPi * Mathf.Lerp(780f, 240f, u) / SampleRate;
                float pop = OscSquare(phase, 0.4f) * 0.3f * Mathf.Exp(-t * 36f);
                float env = Mathf.Exp(-t * 24f) * (1f - SmoothStep(0.78f, 1f, u));
                buf[i] = (crisp * 0.75f + pop) * env;
            }
            return buf;
        }

        #endregion

        #region R3 UI / Common (2)

        // 0.15s 까투리톡 발신: 경쾌한 상승 메신저 팝
        private static float[] CreateChatSend()
        {
            int n = ToSamples(0.15f);
            float[] buf = new float[n];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(620f, 1280f, Mathf.Pow(u, 0.55f));
                p1 += TwoPi * freq / SampleRate;
                p2 += TwoPi * (freq * 2f) / SampleRate;

                float tone = OscSine(p1) * 0.75f + OscSine(p2) * 0.25f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.2f)) * Mathf.Exp(-t * 14f);
                buf[i] = tone * env;
            }
            return buf;
        }

        // 0.26s 까투리톡 수신: 맑은 2음 메신저 딩-동 (0.55s 간격 연속 수신에도 깔끔)
        private static float[] CreateChatReceive()
        {
            float[] notes = { 880f, 1318.51f }; // A5 -> E6
            return SynthesizeArpeggio(notes, 0.08f, 0.26f, triangleMix: 0.15f, shimmer: false);
        }

        #endregion

        #region R3 MEMEZ (5)

        // 0.24s 텔레포트: 레트로 고속 주파수 워프
        private static float[] CreateMemezTeleport()
        {
            int n = ToSamples(0.24f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                // 급상승 후 급하강 워프 + 트레몰로
                float arch = Mathf.Sin(Mathf.PI * u);
                float freq = 280f + 1320f * arch * arch + 180f * Mathf.Sin(t * 95f);
                p += TwoPi * freq / SampleRate;

                float wave = OscSquare(p, 0.5f) * 0.45f + OscTriangle(p * 1.5f) * 0.45f;
                float env = Mathf.Sin(Mathf.PI * u) * 0.85f + 0.15f * Mathf.Exp(-t * 10f);
                buf[i] = wave * env;
            }
            return buf;
        }

        // 0.16s 짧은 글리치/오염 스파크
        private static float[] CreateGlitchShort()
        {
            int n = ToSamples(0.16f);
            float[] buf = new float[n];
            var rng = new System.Random(1017);
            float held = 0f;
            int holdStep = 12;
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                if (i % holdStep == 0)
                {
                    held = (float)(rng.NextDouble() * 2.0 - 1.0);
                    holdStep = rng.Next(6, 28);
                }

                float freq = (i / 400) % 2 == 0 ? 420f : 980f;
                p += TwoPi * freq / SampleRate;
                float env = (u < 0.1f ? u / 0.1f : 1f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = Quantize(held * 0.65f + OscSquare(p, 0.3f) * 0.35f, 5) * env;
            }
            return buf;
        }

        // 0.28s 화면 반전 글리치: 비트크러시 스윕 + 고압 스파크
        private static float[] CreateMemezScreenGlitch()
        {
            int n = ToSamples(0.28f);
            float[] buf = new float[n];
            var rng = new System.Random(1018);
            float p1 = 0f, p2 = 0f, held = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                if (i % 18 == 0)
                    held = (float)(rng.NextDouble() * 2.0 - 1.0);

                float f1 = Mathf.Lerp(180f, 1200f, (u * 3f) % 1f);
                p1 += TwoPi * f1 / SampleRate;
                p2 += TwoPi * 60f / SampleRate;

                float gate = Mathf.Sin(t * 72f) > -0.2f ? 1f : 0.25f;
                float raw = OscSaw(p1) * 0.45f + OscSquare(p2, 0.5f) * 0.25f + held * 0.45f;
                float env = (1f - SmoothStep(0.78f, 1f, u));
                buf[i] = Quantize(raw, 4) * gate * env;
            }
            return buf;
        }

        // 0.38s 보스 소환 포탈 (MEMEZ/Bonzi 공용)
        private static float[] CreateBossSummon()
        {
            int n = ToSamples(0.38f);
            float[] buf = new float[n];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = u < 0.35f
                    ? Mathf.Lerp(520f, 260f, u / 0.35f)
                    : Mathf.Lerp(260f, 960f, (u - 0.35f) / 0.65f);
                p1 += TwoPi * freq / SampleRate;
                p2 += TwoPi * (freq * 1.5f) / SampleRate;

                float wave = OscSquare(p1, 0.35f) * 0.4f + OscSine(p2) * 0.45f;
                float trem = 0.78f + 0.22f * Mathf.Sin(t * 48f);
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.15f)) * (1f - SmoothStep(0.78f, 1f, u));
                buf[i] = wave * trem * env;
            }
            return buf;
        }

        // 0.30s 창 표류(WindowDrift): 우블/슬라이드 아케이드 톤
        private static float[] CreateWindowDrift()
        {
            int n = ToSamples(0.30f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float wobble = Mathf.Sin(t * 36f) * 85f;
                float freq = Mathf.Lerp(420f, 240f, u) + wobble;
                p += TwoPi * Mathf.Max(80f, freq) / SampleRate;

                float wave = OscTriangle(p) * 0.7f + OscSine(p * 2f) * 0.25f;
                float env = Mathf.Sin(Mathf.PI * u) * 0.9f + 0.1f * Mathf.Exp(-t * 8f);
                buf[i] = wave * env;
            }
            return buf;
        }

        #endregion

        #region R3 Bonzi (5)

        // 0.28s 본지 점프: 코믹 보잉(boing) 상승 스윕
        private static float[] CreateBonziJump()
        {
            int n = ToSamples(0.28f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(170f, 640f, Mathf.Pow(u, 0.7f)) + Mathf.Sin(t * 52f) * 28f;
                p += TwoPi * freq / SampleRate;

                float wave = OscTriangle(p) * 0.6f + OscSquare(p, 0.45f) * 0.3f;
                float env = (u < 0.08f ? u / 0.08f : 1f) * Mathf.Exp(-t * 5.5f) * (1f - SmoothStep(0.82f, 1f, u));
                buf[i] = wave * env;
            }
            return buf;
        }

        // 0.26s 본지 착지: 묵직한 저역 쿵! + 창문 진동
        private static float[] CreateBonziLand()
        {
            int n = ToSamples(0.26f);
            float[] buf = new float[n];
            var rng = new System.Random(1022);
            float p = 0f, rattleP = 0f;
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(145f, 38f, Mathf.Pow(u, 0.38f));
                p += TwoPi * freq / SampleRate;
                rattleP += TwoPi * 95f / SampleRate;

                float thump = OscSine(p) * Mathf.Exp(-t * 13f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = LowPass(lp, noise, 0.14f);
                float rattle = (lp * 0.5f + OscTriangle(rattleP) * 0.3f) * Mathf.Exp(-t * 22f);

                buf[i] = (thump * 0.85f + rattle * 0.45f) * (1f - SmoothStep(0.82f, 1f, u));
            }
            return buf;
        }

        // 0.16s 바나나 투척: 코믹 회전 휙- 휘슬
        private static float[] CreateBananaThrow()
        {
            int n = ToSamples(0.16f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float spin = Mathf.Sin(t * 75f) * 140f;
                float freq = Mathf.Lerp(460f, 920f, Mathf.Sin(Mathf.PI * u * 0.7f)) + spin;
                p += TwoPi * Mathf.Max(120f, freq) / SampleRate;

                float wave = OscSine(p) * 0.7f + OscTriangle(p * 2f) * 0.25f;
                float env = Mathf.Sin(Mathf.PI * u) * Mathf.Exp(-t * 7f);
                buf[i] = wave * env;
            }
            return buf;
        }

        // 0.32s "HEY!" 경고 비프 (2연속 긴박 경보)
        private static float[] CreateHeyWarn()
        {
            int n = ToSamples(0.32f);
            float[] buf = new float[n];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                // 2개의 경고 펄스 (0~0.42, 0.50~0.95)
                float pulseEnv = 0f;
                if (u < 0.42f) pulseEnv = Mathf.Sin(Mathf.PI * (u / 0.42f));
                else if (u > 0.50f && u < 0.96f) pulseEnv = Mathf.Sin(Mathf.PI * ((u - 0.50f) / 0.46f));

                float baseFreq = u < 0.45f ? 740f : 880f;
                p1 += TwoPi * baseFreq / SampleRate;
                p2 += TwoPi * (baseFreq * 1.33f) / SampleRate;

                float tone = OscSquare(p1, 0.35f) * 0.45f + OscSine(p2) * 0.40f;
                buf[i] = tone * pulseEnv;
            }
            return buf;
        }

        // 0.45s "HEY!" 충격파 발동: 강력한 브라스/신스 블래스트 + 서브 폭발
        private static float[] CreateHeyShockwave()
        {
            int n = ToSamples(0.45f);
            float[] buf = new float[n];
            var rng = new System.Random(1025);
            float pSub = 0f, pA = 0f, pB = 0f;
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;

                float subFreq = Mathf.Lerp(130f, 36f, Mathf.Pow(u, 0.45f));
                pSub += TwoPi * subFreq / SampleRate;
                pA += TwoPi * 220f / SampleRate;
                pB += TwoPi * 226f / SampleRate; // 디튠 블래스트

                float brass = OscSaw(pA) * 0.35f + OscSaw(pB) * 0.35f;
                lp = LowPass(lp, brass, Mathf.Lerp(0.45f, 0.08f, u));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f) * 0.35f;
                float sub = OscSine(pSub) * Mathf.Exp(-t * 7f) * 0.70f;

                float env = (u < 0.03f ? u / 0.03f : 1f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = (sub + lp * Mathf.Exp(-t * 5f) + noise) * env;
            }
            return buf;
        }

        #endregion

        #region R3 ILOVEYOU / Clear (9)

        // 0.30s 러브레터 조준선 락온: 2단 고주파 스캔 핑
        private static float[] CreateLoveLetterAim()
        {
            int n = ToSamples(0.30f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float freq = u < 0.5f ? 1174.66f : 1567.98f; // D6 -> G6
                p += TwoPi * freq / SampleRate;

                float pingEnv = u < 0.45f
                    ? Mathf.Exp(-(u / 0.45f) * 4.5f) * (u < 0.04f ? u / 0.04f : 1f)
                    : (u > 0.48f ? Mathf.Exp(-((u - 0.48f) / 0.52f) * 4.5f) * (u < 0.52f ? (u - 0.48f) / 0.04f : 1f) : 0f);

                buf[i] = (OscSine(p) * 0.75f + OscTriangle(p * 2f) * 0.2f) * pingEnv;
            }
            return buf;
        }

        // 0.18s 러브레터 발사: 날카로운 투사 슬라이스 + 스냅
        private static float[] CreateLoveLetterFire()
        {
            int n = ToSamples(0.18f);
            float[] buf = new float[n];
            var rng = new System.Random(1027);
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(1450f, 340f, Mathf.Pow(u, 0.45f));
                p += TwoPi * freq / SampleRate;

                float snap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 95f) * 0.4f;
                float blade = (OscSaw(p) * 0.45f + OscSine(p) * 0.45f) * Mathf.Exp(-t * 16f);
                buf[i] = (snap + blade) * (1f - SmoothStep(0.80f, 1f, u));
            }
            return buf;
        }

        // 0.36s 붉은 말풍선 돌진: 저역 도플러 럼블 + 고속 휘파람
        private static float[] CreateBubbleRush()
        {
            int n = ToSamples(0.36f);
            float[] buf = new float[n];
            var rng = new System.Random(1028);
            float pLow = 0f, pHigh = 0f, lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float arch = Mathf.Sin(Mathf.PI * u);
                pLow += TwoPi * Mathf.Lerp(110f, 220f, arch) / SampleRate;
                pHigh += TwoPi * Mathf.Lerp(420f, 960f, u) / SampleRate;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = LowPass(lp, white, 0.08f + 0.24f * arch);

                float rush = OscSaw(pLow) * 0.38f + OscTriangle(pHigh) * 0.28f + lp * 0.55f;
                float env = Mathf.Pow(Mathf.Max(0f, arch), 0.65f);
                buf[i] = rush * env;
            }
            return buf;
        }

        // 0.40s 채팅 오염 활성화: 어두운 하행 트라이톤 글리치 + 부식음
        private static float[] CreateCorruptionActivate()
        {
            int n = ToSamples(0.40f);
            float[] buf = new float[n];
            var rng = new System.Random(1029);
            float p1 = 0f, p2 = 0f, held = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                if (i % 16 == 0) held = (float)(rng.NextDouble() * 2.0 - 1.0);

                float f = Mathf.Lerp(420f, 105f, Mathf.Pow(u, 0.7f));
                p1 += TwoPi * f / SampleRate;
                p2 += TwoPi * (f * 1.414f) / SampleRate;

                float corrupt = Quantize(OscSaw(p1) * 0.4f + OscSquare(p2, 0.35f) * 0.35f + held * 0.35f, 5);
                float env = (u < 0.06f ? u / 0.06f : 1f) * Mathf.Exp(-t * 4.5f) * (1f - SmoothStep(0.80f, 1f, u));
                buf[i] = corrupt * env;
            }
            return buf;
        }

        // 0.12s 말풍선 팝! 경쾌+디지털 공명 팝
        private static float[] CreateBubblePop()
        {
            int n = ToSamples(0.12f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(320f, 1050f, Mathf.Pow(u, 0.35f));
                p += TwoPi * freq / SampleRate;

                float env = Mathf.Exp(-t * 32f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = (OscSine(p) * 0.75f + OscTriangle(p * 2f) * 0.25f) * env;
            }
            return buf;
        }

        // 0.045s 기계식/OS 타이핑 클릭 틱 (연타용 -6dBFS)
        private static float[] CreateTypingTick()
        {
            int n = ToSamples(0.045f);
            float[] buf = new float[n];
            var rng = new System.Random(1031);
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                p += TwoPi * Mathf.Lerp(2400f, 750f, u) / SampleRate;

                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 160f) * 0.65f;
                float body = OscTriangle(p) * Mathf.Exp(-t * 110f) * 0.45f;
                buf[i] = (click + body) * (1f - SmoothStep(0.70f, 1f, u));
            }
            return buf;
        }

        // 0.42s 분신 타락 변이: 음산한 디튠 하강 코드 + 비트크러시
        private static float[] CreateCloneCorrupt()
        {
            int n = ToSamples(0.42f);
            float[] buf = new float[n];
            var rng = new System.Random(1032);
            float p1 = 0f, p2 = 0f, held = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                if (i % 14 == 0) held = (float)(rng.NextDouble() * 2.0 - 1.0);

                float f1 = Mathf.Lerp(580f, 165f, Mathf.Pow(u, 0.6f));
                p1 += TwoPi * f1 / SampleRate;
                p2 += TwoPi * (f1 * 1.189f) / SampleRate; // 단3도/불안정 디튠

                float mod = 0.7f + 0.3f * Mathf.Sin(t * 62f);
                float tone = Quantize(OscSaw(p1) * 0.45f + OscSquare(p2, 0.4f) * 0.35f + held * 0.25f, 6);
                float env = (u < 0.05f ? u / 0.05f : 1f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = tone * mod * env;
            }
            return buf;
        }

        // 0.11s 타락 분신의 적 탄환 발사 (연타용 -6dBFS)
        private static float[] CreateEnemyShot()
        {
            int n = ToSamples(0.11f);
            float[] buf = new float[n];
            float p = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(780f, 260f, Mathf.Pow(u, 0.55f));
                p += TwoPi * freq / SampleRate;

                float wave = OscSquare(p, 0.35f) * 0.4f + OscTriangle(p) * 0.5f;
                float env = Mathf.Exp(-t * 30f) * (1f - SmoothStep(0.75f, 1f, u));
                buf[i] = wave * env;
            }
            return buf;
        }

        // 0.95s (<= 1.1s) 스테이지 1/2 클리어 팡파레 (C5-E5-G5-C6 밝은 4음 아르페지오 + 화음 서스테인)
        private static float[] CreateStageClear()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            float stepSec = 0.105f;
            int n = ToSamples(0.95f);
            float[] buf = new float[n];

            for (int idx = 0; idx < notes.Length; idx++)
            {
                int start = ToSamples(idx * stepSec);
                float freq = notes[idx];
                bool isFinal = idx == notes.Length - 1;
                float noteDur = isFinal ? (0.95f - idx * stepSec) : 0.24f;
                int len = Mathf.Min(n - start, ToSamples(noteDur));
                float decay = isFinal ? 3.2f : 8.5f;

                float p1 = 0f, p2 = 0f, p3 = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float u = (float)i / len;
                    p1 += TwoPi * freq / SampleRate;
                    p2 += TwoPi * (freq * 2f) / SampleRate;
                    p3 += TwoPi * (freq * 0.5f) / SampleRate;

                    float env = (u < 0.03f ? u / 0.03f : 1f) * Mathf.Exp(-t * decay) * (1f - SmoothStep(0.78f, 1f, u));
                    float voice = OscTriangle(p1) * 0.55f + OscSine(p2) * 0.25f + OscSine(p3) * 0.25f;
                    buf[start + i] += voice * env * (isFinal ? 1.0f : 0.72f);
                }
            }

            return buf;
        }

        #endregion

        #region DSP Helpers & Mastering

        private const float TwoPi = 2f * Mathf.PI;

        private static int ToSamples(float seconds) => Mathf.Max(1, Mathf.RoundToInt(SampleRate * seconds));

        private static float OscSine(float phase) => Mathf.Sin(phase);

        private static float OscSquare(float phase, float duty)
        {
            float p = (phase / TwoPi) % 1f;
            if (p < 0f) p += 1f;
            return p < duty ? 1f : -1f;
        }

        private static float OscSaw(float phase)
        {
            float p = (phase / TwoPi) % 1f;
            if (p < 0f) p += 1f;
            return 2f * p - 1f;
        }

        private static float OscTriangle(float phase)
        {
            float p = (phase / TwoPi) % 1f;
            if (p < 0f) p += 1f;
            return 1f - 4f * Mathf.Abs(p - 0.5f);
        }

        private static float LowPass(float prev, float input, float alpha)
        {
            return prev + Mathf.Clamp01(alpha) * (input - prev);
        }

        private static float HighPass(float input, ref float prevIn, ref float prevOut, float coeff)
        {
            float outVal = coeff * (prevOut + input - prevIn);
            prevIn = input;
            prevOut = outVal;
            return outVal;
        }

        private static float Quantize(float value, int levels)
        {
            return Mathf.Round(value * levels) / levels;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float[] SynthesizeArpeggio(float[] notes, float stepSec, float totalSec, float triangleMix, bool shimmer)
        {
            int n = ToSamples(totalSec);
            float[] buf = new float[n];

            for (int idx = 0; idx < notes.Length; idx++)
            {
                int start = ToSamples(idx * stepSec);
                float remain = totalSec - idx * stepSec;
                int len = Mathf.Min(n - start, ToSamples(remain));
                float freq = notes[idx];
                float p1 = 0f, p2 = 0f;

                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / SampleRate;
                    float u = (float)i / len;
                    p1 += TwoPi * freq / SampleRate;
                    p2 += TwoPi * (freq * 2f) / SampleRate;

                    float baseWave = OscSine(p1) * (1f - triangleMix) + OscTriangle(p1) * triangleMix;
                    if (shimmer)
                        baseWave += OscSine(p2) * 0.20f;

                    float env = (u < 0.04f ? u / 0.04f : 1f) * Mathf.Exp(-t * 11f) * (1f - SmoothStep(0.75f, 1f, u));
                    buf[start + i] += baseWave * env;
                }
            }

            return buf;
        }

        private static void FinalizeBuffer(float[] samples, float targetPeak, bool isSeamlessLoop)
        {
            if (samples == null || samples.Length == 0)
                return;

            for (int i = 0; i < samples.Length; i++)
            {
                if (float.IsNaN(samples[i]) || float.IsInfinity(samples[i]))
                    samples[i] = 0f;
            }

            if (!isSeamlessLoop)
            {
                // DC 오프셋 제거
                double sum = 0.0;
                for (int i = 0; i < samples.Length; i++)
                    sum += samples[i];
                float dc = (float)(sum / samples.Length);
                for (int i = 0; i < samples.Length; i++)
                    samples[i] -= dc;

                // 시작/끝 5ms 페이드 인/아웃으로 DC 팝 노이즈 방지
                int fade = Mathf.Min(FadeSamples, samples.Length / 4);
                for (int i = 0; i < fade; i++)
                {
                    float wIn = SmoothStep(0f, 1f, (float)i / fade);
                    float wOut = SmoothStep(0f, 1f, (float)i / fade);
                    samples[i] *= wIn;
                    samples[samples.Length - 1 - i] *= wOut;
                }
            }
            else
            {
                // 루프 경계가 정확히 0(zero-crossing)이 되도록 양 끝 미세 정렬
                int edgeFade = Mathf.Min(64, samples.Length / 16);
                for (int i = 0; i < edgeFade; i++)
                {
                    float w = (float)i / edgeFade;
                    samples[i] *= w;
                    samples[samples.Length - 1 - i] *= w;
                }
            }

            // 피크 노멀라이징 (-3 dBFS = 0.70 또는 -6 dBFS = 0.50)
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float abs = Mathf.Abs(samples[i]);
                if (abs > peak)
                    peak = abs;
            }

            if (peak > 1e-5f)
            {
                float gain = targetPeak / peak;
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = Mathf.Clamp(samples[i] * gain, -1f, 1f);
            }
            else
            {
                Debug.LogError("[ProceduralSfxAssetGenerator] 합성된 오디오 버퍼가 무음입니다.");
            }
        }

        #endregion

        #region WAV Writer & AudioImporter

        private static void WriteMono16BitWav(string path, float[] samples)
        {
            const short channels = 1;
            const short bitsPerSample = 16;
            int byteRate = SampleRate * channels * (bitsPerSample / 8);
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            int dataByteCount = samples.Length * blockAlign;

            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = new BinaryWriter(stream);

            // RIFF 헤더
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataByteCount);
            writer.Write(new[] { 'W', 'A', 'V', 'E' });

            // fmt 청크
            writer.Write(new[] { 'f', 'm', 't', ' ' });
            writer.Write(16); // PCM 서브청크 크기
            writer.Write((short)1); // PCM 포맷
            writer.Write(channels);
            writer.Write(SampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);

            // data 청크
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(dataByteCount);

            for (int i = 0; i < samples.Length; i++)
            {
                float clamped = Mathf.Clamp(samples[i], -1f, 1f);
                short pcm = (short)Mathf.RoundToInt(clamped * 32767f);
                writer.Write(pcm);
            }
        }

        private static bool ConfigureAudioImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[ProceduralSfxAssetGenerator] AudioImporter를 찾을 수 없습니다: {assetPath}");
                return false;
            }

            importer.forceToMono = true;

            AudioImporterSampleSettings sampleSettings = importer.defaultSampleSettings;
            sampleSettings.loadType = AudioClipLoadType.DecompressOnLoad;
            sampleSettings.compressionFormat = AudioCompressionFormat.PCM;
            sampleSettings.preloadAudioData = true;
            importer.defaultSampleSettings = sampleSettings;

            // normalize는 public 프로퍼티로 노출되지 않으므로 SerializedObject로 m_Normalize = false 설정
            var so = new SerializedObject(importer);
            var normalizeProp = so.FindProperty("m_Normalize");
            if (normalizeProp != null)
            {
                normalizeProp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            importer.SaveAndReimport();
            return true;
        }

        #endregion
    }
}
#endif
