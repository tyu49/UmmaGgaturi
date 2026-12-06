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
                if (entry != null && entry.clip != null) _soundDict[entry.type] = entry;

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
            if (type == SoundType.None || !_soundDict.TryGetValue(type, out var entry)) return;

            float now = Time.unscaledTime;
            if (_lastPlayTime.TryGetValue(type, out float last) && now - last < sameSoundInterval) return;
            _lastPlayTime[type] = now;

            var source = _sfxSources[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxSources.Length;

            source.pitch = entry.randomizePitch ? 1f + Random.Range(-randomPitchRange, randomPitchRange) : 1f;
            source.PlayOneShot(entry.clip, entry.volume);
        }
        
        public static void PlayLoop(SoundType type)
        {
            if (Instance == null || !Instance._soundDict.TryGetValue(type, out var entry)) return;

            var source = Instance._loopSource;
            if (source.isPlaying && source.clip == entry.clip) return;
            source.clip = entry.clip;
            source.volume = entry.volume;
            source.Play();
        }

        public static void StopLoop()
        {
            if (Instance != null) Instance._loopSource.Stop();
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
