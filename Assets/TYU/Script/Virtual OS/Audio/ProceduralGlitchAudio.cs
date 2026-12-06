using UnityEngine;

namespace TYU.Script.Virtual_OS.Audio
{
    /// <summary>
    /// 3번째 스테이지(ILOVEYOU) 전용 루프 노이즈 클립과 클리어 시
    /// 소리 겹침 -> 노트북/PC 강제 전원 차단("탁!") 하드 컷 오디오를 프로시저럴 생성합니다.
    /// 추후 실제 음원 파일이 준비되면 StageAudioDirector 인스펙터에서 바로 교체할 수 있습니다.
    /// </summary>
    public static class ProceduralGlitchAudio
    {
        private const int SampleRate = 44100;

        /// <summary>
        /// 시작·끝 크로스페이드로 이음새 없는 아날로그/디지털 정전기 노이즈 루프 클립을 생성합니다.
        /// </summary>
        public static AudioClip CreateNoiseLoopClip(float durationSeconds = 4f)
        {
            int totalSamples = Mathf.Max(SampleRate, Mathf.RoundToInt(SampleRate * durationSeconds));
            int crossfadeSamples = Mathf.Min(totalSamples / 8, SampleRate / 5);
            int rawLength = totalSamples + crossfadeSamples;

            var raw = new float[rawLength];
            var rng = new System.Random(19990504);

            // 핑크/브라운 저역 히스 + 고주파 정전기 + 간헐적 디지털 지직거림(크래클)
            float b0 = 0f, b1 = 0f, b2 = 0f;
            float crackleEnv = 0f;
            float heldSample = 0f;
            int holdCounter = 0;

            for (int i = 0; i < rawLength; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // 간단한 3극 핑크 필터로 귀가 피로하지 않은 아날로그 화이트/핑크 노이즈 생성
                b0 = 0.99765f * b0 + white * 0.0990460f;
                b1 = 0.96300f * b1 + white * 0.2965164f;
                b2 = 0.57000f * b2 + white * 1.0526913f;
                float pink = (b0 + b1 + b2 + white * 0.1848f) * 0.14f;

                // 간헐적인 디지털 지직거림(크래클 / 짧은 샘플 홀드)
                if (rng.NextDouble() < 0.00055)
                    crackleEnv = 0.55f + (float)rng.NextDouble() * 0.45f;
                crackleEnv *= 0.992f;

                if (holdCounter <= 0)
                {
                    heldSample = white;
                    holdCounter = crackleEnv > 0.05f ? rng.Next(4, 18) : 1;
                }
                else
                {
                    holdCounter--;
                }

                // 미세한 60Hz CRT/전원 험
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * i / SampleRate) * 0.018f;
                float sample = pink + white * 0.045f + heldSample * crackleEnv * 0.32f + hum;
                raw[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            // 루프 시작과 끝을 선형 크로스페이드해 루프 경계 클릭음 제거
            var data = new float[totalSamples];
            for (int i = 0; i < totalSamples; i++)
                data[i] = raw[i];

            for (int i = 0; i < crossfadeSamples; i++)
            {
                float t = (float)i / crossfadeSamples;
                data[i] = Mathf.Lerp(raw[totalSamples + i], raw[i], t);
            }

            var clip = AudioClip.Create("Procedural_Stage3_Noise", totalSamples, 1, SampleRate, stream: false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 3번째 스테이지 클리어 시 컴퓨터/노트북이 갑자기 셧다운될 때처럼
        /// 소리가 급격히 겹치며 버벅이다가 날카로운 "탁!" 전원 차단 컷으로 끊기는 클립을 생성합니다.
        /// </summary>
        public static AudioClip CreateHardShutdownCutClip()
        {
            const float overlapDuration = 0.34f; // 소리가 겹쳐 스터터되는 구간
            const float popDuration = 0.09f;     // "탁!" 전원 차단 임펄스 + 저주파 파워다운 덤프
            const float silenceTail = 0.05f;     // 완전 무음 마감
            float totalDuration = overlapDuration + popDuration + silenceTail;

            int totalSamples = Mathf.RoundToInt(SampleRate * totalDuration);
            int overlapEnd = Mathf.RoundToInt(SampleRate * overlapDuration);
            int popEnd = Mathf.RoundToInt(SampleRate * (overlapDuration + popDuration));

            var data = new float[totalSamples];
            var rng = new System.Random(20000504);

            // 1) 겹침/스터터 페이즈: 여러 음정과 버퍼 프리즈 노이즈가 겹쳐지며 점점 커지다 컷 직전 피크 도달
            float[] freqs = { 185f, 277f, 415f, 622f, 930f };
            int stutterChunk = SampleRate / 38; // ~26ms 디지털 버퍼 걸림 효과
            var chunkBuf = new float[stutterChunk];
            for (int c = 0; c < stutterChunk; c++)
            {
                float tSec = (float)c / SampleRate;
                float tone = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    tone += Mathf.Sin(2f * Mathf.PI * freqs[f] * tSec) * (0.16f / (1f + f * 0.2f));
                float n = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
                chunkBuf[c] = tone + n;
            }

            for (int i = 0; i < overlapEnd; i++)
            {
                float progress = (float)i / overlapEnd;
                float tSec = (float)i / SampleRate;

                // 다중 중첩 스터터 (진행될수록 피치가 살짝씩 어긋나며 겹쳐짐)
                int idxA = i % stutterChunk;
                int idxB = (int)(i * (1.0f + progress * 0.35f)) % stutterChunk;
                int idxC = (int)(i * (0.72f + progress * 0.22f)) % stutterChunk;
                float layered = chunkBuf[idxA] * 0.55f + chunkBuf[idxB] * 0.45f + chunkBuf[idxC] * 0.35f;

                // 노이즈 겹침 증가 + 하드 클리핑으로 스피커 과부하 느낌
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (120f + progress * 190f) * tSec)) * 0.22f;
                float env = Mathf.Lerp(0.45f, 1.0f, progress * progress);
                float mixed = (layered + white * (0.28f + progress * 0.32f) + buzz) * env;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(mixed * 1.45f), -0.98f, 0.98f);
            }

            // 2) 전원 차단 "탁!" 임펄스 + 저주파 스피커 방전 덤프 (매우 짧고 단단하게 끊김)
            float phase = 0f;
            for (int i = overlapEnd; i < popEnd; i++)
            {
                int local = i - overlapEnd;
                float localSec = (float)local / SampleRate;
                float localNorm = (float)local / Mathf.Max(1, popEnd - overlapEnd);

                // 처음 4ms의 날카로운 DC 스파이크 + 고주파 "탁!" 클릭
                float clickEnv = Mathf.Exp(-localSec * 420f);
                float clickNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sharpTak = (local < 18 ? 1.0f : clickNoise) * clickEnv * 0.95f;

                // 160Hz -> 38Hz로 급강하하며 35ms 만에 사라지는 노트북/스피커 전원 차단 퍽 소리
                float thumpFreq = Mathf.Lerp(165f, 36f, Mathf.Pow(localNorm, 0.55f));
                phase += 2f * Mathf.PI * thumpFreq / SampleRate;
                float thumpEnv = Mathf.Exp(-localSec * 52f);
                float thump = Mathf.Sin(phase) * thumpEnv * 0.72f;

                // 끝부분 급속 게이트로 완벽한 하드 컷
                float gate = 1f - Mathf.SmoothStep(0.75f, 1f, localNorm);
                data[i] = Mathf.Clamp((sharpTak + thump) * gate, -1f, 1f);
            }

            // 3) silenceTail은 0f 유지

            var clip = AudioClip.Create("Procedural_HardShutdown_Cut", totalSamples, 1, SampleRate, stream: false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
