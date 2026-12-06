using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using TYU.Script;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SUNFISHH.Scripts.Sound
{
    public class SoundManager : MonoBehaviour
    {
        [Serializable]
        private class SoundEntry
        {
            public SoundType type;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            public bool randomizePitch;
            [Min(0f)] public float minInterval;
            public AudioClip[] variants;
        }

        [Serializable]
        private class SceneBgm
        {
            public string sceneName;
            public AudioClip clip;
        }

        [Header("SFX")]
        [SerializeField] private List<SoundEntry> sounds = new();
        [SerializeField, Min(1)] private int sfxChannelCount = 8;
        [SerializeField, Range(0f, 0.5f)] private float randomPitchRange = 0.1f;
        [SerializeField] private float sameSoundInterval = 0.05f; 
        [SerializeField] private bool uiClickSound = true;

        [Header("BGM")]
        [SerializeField] private List<SceneBgm> sceneBgms = new();
        [SerializeField] private AudioClip gameOverBgm;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;

        [Header("Mixer")]
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup bgmGroup;

        public static SoundManager Instance { get; private set; }

        private readonly Dictionary<SoundType, SoundEntry> _soundDict = new();
        private readonly Dictionary<SoundType, float> _lastPlayTime = new();
        private readonly List<RaycastResult> _raycastResults = new();
        private AudioSource[] _sfxSources;
        private AudioSource _loopSource;
        private AudioSource _bgmSource;
        private int _sfxIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            foreach (var entry in sounds)
                if (entry != null && entry.type != SoundType.None && ResolveClip(entry) != null) _soundDict[entry.type] = entry;

            _sfxSources = new AudioSource[sfxChannelCount];
            for (int i = 0; i < sfxChannelCount; i++) _sfxSources[i] = CreateSource(sfxGroup);
            _loopSource = CreateSource(sfxGroup);
            _loopSource.loop = true;
            _bgmSource = CreateSource(bgmGroup);
            _bgmSource.loop = true;

            SceneManager.sceneLoaded += HandleSceneLoaded;
            EventBus<CombatEndEvent>.Subscribe(HandleCombatEnd);
            PlaySceneBgm(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            EventBus<CombatEndEvent>.Unsubscribe(HandleCombatEnd);
        }

        private void Update()
        {
            if (!uiClickSound || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (IsPointerOnSelectable()) PlaySfx(SoundType.Click);
        }

        private AudioSource CreateSource(AudioMixerGroup group)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            return source;
        }

        #region SFX

        public static void Play(SoundType type)
        {
            if (Instance != null) Instance.PlaySfx(type);
        }

        public void PlaySfx(SoundType type)
        {
            if (type == SoundType.None || _sfxSources == null || _sfxSources.Length == 0 || !_soundDict.TryGetValue(type, out var entry)) return;

            var clip = ResolveClip(entry);
            if (clip == null) return;

            float interval = entry.minInterval > 0f ? entry.minInterval : sameSoundInterval;
            float now = Time.unscaledTime;
            if (_lastPlayTime.TryGetValue(type, out float last) && now - last < interval) return;
            _lastPlayTime[type] = now;

            var source = _sfxSources[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxSources.Length;

            source.pitch = entry.randomizePitch ? 1f + Random.Range(-randomPitchRange, randomPitchRange) : 1f;
            source.PlayOneShot(clip, entry.volume);
        }
        
        public static void PlayLoop(SoundType type)
        {
            if (type == SoundType.None || Instance == null || Instance._loopSource == null || !Instance._soundDict.TryGetValue(type, out var entry)) return;

            var source = Instance._loopSource;
            if (source.isPlaying && IsClipInEntry(entry, source.clip)) return;

            var clip = ResolveClip(entry);
            if (clip == null) return;

            source.clip = clip;
            source.volume = entry.volume;
            source.Play();
        }

        public static void StopLoop()
        {
            if (Instance != null && Instance._loopSource != null) Instance._loopSource.Stop();
        }

        private static AudioClip ResolveClip(SoundEntry entry)
        {
            if (entry == null) return null;

            if (entry.variants != null && entry.variants.Length > 0)
            {
                int validCount = 0;
                for (int i = 0; i < entry.variants.Length; i++)
                {
                    if (entry.variants[i] != null) validCount++;
                }

                if (validCount > 0)
                {
                    int target = Random.Range(0, validCount);
                    for (int i = 0; i < entry.variants.Length; i++)
                    {
                        var variant = entry.variants[i];
                        if (variant == null) continue;
                        if (target == 0) return variant;
                        target--;
                    }
                }
            }

            return entry.clip;
        }

        private static bool IsClipInEntry(SoundEntry entry, AudioClip clip)
        {
            if (entry == null || clip == null) return false;
            if (entry.clip == clip) return true;

            if (entry.variants != null)
            {
                for (int i = 0; i < entry.variants.Length; i++)
                {
                    if (entry.variants[i] == clip) return true;
                }
            }

            return false;
        }

        private bool IsPointerOnSelectable()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            var data = new PointerEventData(eventSystem) { position = Mouse.current.position.ReadValue() };
            _raycastResults.Clear();
            eventSystem.RaycastAll(data, _raycastResults);
            if (_raycastResults.Count == 0) return false;

            var selectable = _raycastResults[0].gameObject.GetComponentInParent<Selectable>();
            return selectable != null && selectable.IsInteractable();
        }

        #endregion

        #region BGM

        public void PlayBgm(AudioClip clip, bool loop = true)
        {
            if (_bgmSource == null) return;
            if (clip == null)
            {
                _bgmSource.Stop();
                return;
            }
            if (_bgmSource.isPlaying && _bgmSource.clip == clip) return;

            _bgmSource.clip = clip;
            _bgmSource.loop = loop;
            _bgmSource.volume = bgmVolume;
            _bgmSource.Play();
        }

        private void PlaySceneBgm(string sceneName)
        {
            var bgm = sceneBgms.Find(b => b.sceneName == sceneName);
            if (bgm != null) PlayBgm(bgm.clip);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StopLoop();
            PlaySceneBgm(scene.name);
        }

        private void HandleCombatEnd(CombatEndEvent evt)
        {
            if (evt.IsClear) return;
            StopLoop();
            PlayBgm(gameOverBgm, false);
        }

        #endregion
    }
}
