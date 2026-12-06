using System.Collections;
using SUNFISHH.Scripts.Enemy.Bonzi;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Combat;
using TYU.Script.Virtual_OS.GgaturiTok.Stage4;
using TYU.Script.Virtual_OS.Virus.Viruses;
using UnityEngine;
using UnityEngine.Audio;

namespace TYU.Script.Virtual_OS.Audio
{
    /// <summary>
    /// 스테이지별 BGM 및 3번째 스테이지(ILOVEYOU) 노이즈·클리어 하드 셧다운 연출을 제어합니다.
    /// 평소 바탕화면은 무음을 유지하며, DesktopAudio.mixer의 BGM/SFX 그룹과 연동됩니다.
    /// </summary>
    public sealed class StageAudioDirector : MonoBehaviour
    {
        public enum AudioMode
        {
            SilentDesktop,
            Stage1Battle,
            Stage2Battle,
            Stage3Noise,
            Stage3Shutdown
        }

        [Header("Mixer Groups (DesktopAudio.mixer 연동)")]
        [SerializeField] private AudioMixerGroup bgmGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Stage BGM Clips")]
        [SerializeField] private AudioClip stage1BattleBgm;
        [SerializeField] private AudioClip stage2BattleBgm;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.55f;

        [Header("Stage 3 (ILOVEYOU) Noise & Shutdown Cut")]
        [Tooltip("비워 두면 프로시저럴 노이즈 루프 클립을 자동 생성합니다.")]
        [SerializeField] private AudioClip stage3NoiseOverride;
        [Tooltip("비워 두면 프로시저럴 겹침->'탁!' 셧다운 컷 클립을 자동 생성합니다.")]
        [SerializeField] private AudioClip stage3ShutdownOverride;
        [SerializeField, Range(0f, 1f)] private float noiseVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float shutdownVolume = 0.9f;

        [Header("Stage 2 Battle Event Channel")]
        [SerializeField] private EventChannelSO stage2BattleChannel;

        private AudioSource _bgmSource;
        private AudioSource _noiseSource;
        private AudioSource _overlapSource;
        private AudioSource _sfxSource;

        private AudioClip _proceduralNoiseClip;
        private AudioClip _proceduralShutdownClip;
        private Coroutine _shutdownRoutine;
        private bool _suppressStage2AutoSync;

        public AudioMode CurrentMode { get; private set; } = AudioMode.SilentDesktop;
        public AudioClip ActiveBgmClip => _bgmSource != null && _bgmSource.isPlaying ? _bgmSource.clip : null;
        public bool IsNoisePlaying => _noiseSource != null && _noiseSource.isPlaying;

        private void Awake()
        {
            _bgmSource = CreateSource(bgmGroup, loop: true);
            _noiseSource = CreateSource(bgmGroup, loop: true);
            _overlapSource = CreateSource(sfxGroup, loop: true);
            _sfxSource = CreateSource(sfxGroup, loop: false);
        }

        private void OnEnable()
        {
            EventBus<MEMEZBattleReady>.Subscribe(OnStage1BattleStarted);
            EventBus<ILoveYouInfectionStarted>.Subscribe(OnStage3InfectionStarted);
            EventBus<ILoveYouBattleReady>.Subscribe(OnStage3BattleStarted);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
            EventBus<CombatDefeatRecoveredEvent>.Subscribe(OnDefeatRecovered);
            if (stage2BattleChannel != null)
                stage2BattleChannel.AddListener<FirstStageBattle>(OnStage2BattleStarted);
        }

        private void OnDisable()
        {
            EventBus<MEMEZBattleReady>.Unsubscribe(OnStage1BattleStarted);
            EventBus<ILoveYouInfectionStarted>.Unsubscribe(OnStage3InfectionStarted);
            EventBus<ILoveYouBattleReady>.Unsubscribe(OnStage3BattleStarted);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            EventBus<CombatDefeatRecoveredEvent>.Unsubscribe(OnDefeatRecovered);
            if (stage2BattleChannel != null)
                stage2BattleChannel.RemoveListener<FirstStageBattle>(OnStage2BattleStarted);

            StopAllStageAudio();
        }

        private void OnDestroy()
        {
            if (_proceduralNoiseClip != null)
            {
                Destroy(_proceduralNoiseClip);
                _proceduralNoiseClip = null;
            }

            if (_proceduralShutdownClip != null)
            {
                Destroy(_proceduralShutdownClip);
                _proceduralShutdownClip = null;
            }
        }

        private void LateUpdate()
        {
            // 외부 BonziGameBattle이 이벤트를 거치지 않고 직접 시작되더라도 2스테이지 BGM을 자동 동기화합니다.
            var bonzi = FindAnyObjectByType<BonziBoss>();
            if (bonzi == null)
            {
                _suppressStage2AutoSync = false;
            }
            else if (!_suppressStage2AutoSync && CurrentMode == AudioMode.SilentDesktop && !bonzi.IsDead)
            {
                EnterStage2Battle();
            }
        }

        private void OnStage1BattleStarted(MEMEZBattleReady _)
        {
            EnterStage1Battle();
        }

        private void OnStage2BattleStarted(FirstStageBattle _)
        {
            EnterStage2Battle();
        }

        private void OnStage3InfectionStarted(ILoveYouInfectionStarted _)
        {
            EnterStage3Noise();
        }

        private void OnStage3BattleStarted(ILoveYouBattleReady _)
        {
            EnterStage3Noise();
        }

        private void OnCombatEnded(CombatEndEvent evt)
        {
            if (evt == null)
                return;

            // 3번째 스테이지(ILOVEYOU, 내부 Stage == 4) 클리어 시: 소리가 겹쳐지다 '탁!' 끊긴 후 무음 복귀
            if (evt.Stage == 4 && evt.IsClear)
            {
                PlayStage3HardShutdownCut();
                return;
            }

            // 1·2스테이지 종료 또는 패배 시: 전투 오디오 정지 -> 평소 바탕화면 무음 유지
            if (evt.Stage == 1 || evt.Stage == 2 || !evt.IsClear)
            {
                if (evt.Stage == 2 || !evt.IsClear)
                    _suppressStage2AutoSync = true;
                StopAllStageAudio();
            }
        }

        private void OnDefeatRecovered(CombatDefeatRecoveredEvent _)
        {
            StopAllStageAudio();
        }

        public void EnterStage1Battle()
        {
            CancelShutdownRoutine();
            StopNoise();
            CurrentMode = AudioMode.Stage1Battle;
            PlayBgm(stage1BattleBgm);
        }

        public void EnterStage2Battle()
        {
            _suppressStage2AutoSync = false;
            CancelShutdownRoutine();
            StopNoise();
            CurrentMode = AudioMode.Stage2Battle;
            PlayBgm(stage2BattleBgm);
        }

        public void EnterStage3Noise()
        {
            CancelShutdownRoutine();
            if (_bgmSource != null)
                _bgmSource.Stop();

            CurrentMode = AudioMode.Stage3Noise;
            AudioClip noise = ResolveNoiseClip();
            if (noise == null || _noiseSource == null)
                return;

            if (_noiseSource.isPlaying && _noiseSource.clip == noise)
                return;

            _noiseSource.clip = noise;
            _noiseSource.pitch = 1f;
            _noiseSource.volume = noiseVolume;
            _noiseSource.Play();
        }

        public void PlayStage3HardShutdownCut()
        {
            CancelShutdownRoutine();
            CurrentMode = AudioMode.Stage3Shutdown;
            _shutdownRoutine = StartCoroutine(HardShutdownCutRoutine());
        }

        public void StopAllStageAudio()
        {
            CancelShutdownRoutine();
            if (_bgmSource != null) _bgmSource.Stop();
            StopNoise();
            if (_overlapSource != null) _overlapSource.Stop();
            SoundManager.StopLoop();
            CurrentMode = AudioMode.SilentDesktop;
        }

        private IEnumerator HardShutdownCutRoutine()
        {
            AudioClip noise = ResolveNoiseClip();
            AudioClip shutdownClip = ResolveShutdownClip();

            // 1) 기존 노이즈 + 피치가 어긋난 겹침 노이즈를 순간적으로 겹쳐 올려 혼선/과부하 연출
            if (_noiseSource != null && noise != null)
            {
                if (!_noiseSource.isPlaying)
                {
                    _noiseSource.clip = noise;
                    _noiseSource.Play();
                }
                _noiseSource.pitch = 1.18f;
                _noiseSource.volume = Mathf.Clamp01(noiseVolume * 1.45f);
            }

            if (_overlapSource != null && noise != null)
            {
                _overlapSource.clip = noise;
                _overlapSource.pitch = 0.78f;
                _overlapSource.volume = Mathf.Clamp01(noiseVolume * 1.35f);
                _overlapSource.Play();
            }

            // 2) 소리가 다 겹쳐지다 '탁!' 끊기는 하드 셧다운 클립 동시 재생
            if (_sfxSource != null && shutdownClip != null)
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(shutdownClip, shutdownVolume);
            }

            // 겹침 구간(~0.34s)이 끝나고 '탁!' 임펄스가 터지는 순간 모든 지속음을 즉시 하드 컷(완전 무음)
            yield return new WaitForSecondsRealtime(0.34f);

            if (_bgmSource != null) _bgmSource.Stop();
            StopNoise();
            if (_overlapSource != null) _overlapSource.Stop();
            SoundManager.StopLoop();

            // "탁!" 여운이 끝난 뒤 평소 바탕화면 무음 상태로 완전히 복귀
            yield return new WaitForSecondsRealtime(0.16f);
            CurrentMode = AudioMode.SilentDesktop;
            _shutdownRoutine = null;
        }

        private void PlayBgm(AudioClip clip)
        {
            if (_bgmSource == null)
                return;

            if (clip == null)
            {
                _bgmSource.Stop();
                return;
            }

            if (_bgmSource.isPlaying && _bgmSource.clip == clip)
                return;

            _bgmSource.clip = clip;
            _bgmSource.pitch = 1f;
            _bgmSource.volume = bgmVolume;
            _bgmSource.Play();
        }

        private void StopNoise()
        {
            if (_noiseSource == null)
                return;

            _noiseSource.Stop();
            _noiseSource.pitch = 1f;
        }

        private void CancelShutdownRoutine()
        {
            if (_shutdownRoutine != null)
            {
                StopCoroutine(_shutdownRoutine);
                _shutdownRoutine = null;
            }

            if (_overlapSource != null)
                _overlapSource.Stop();
        }

        private AudioClip ResolveNoiseClip()
        {
            if (stage3NoiseOverride != null)
                return stage3NoiseOverride;

            if (_proceduralNoiseClip == null)
                _proceduralNoiseClip = ProceduralGlitchAudio.CreateNoiseLoopClip();

            return _proceduralNoiseClip;
        }

        private AudioClip ResolveShutdownClip()
        {
            if (stage3ShutdownOverride != null)
                return stage3ShutdownOverride;

            if (_proceduralShutdownClip == null)
                _proceduralShutdownClip = ProceduralGlitchAudio.CreateHardShutdownCutClip();

            return _proceduralShutdownClip;
        }

        private AudioSource CreateSource(AudioMixerGroup group, bool loop)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.outputAudioMixerGroup = group;
            return src;
        }
    }
}
