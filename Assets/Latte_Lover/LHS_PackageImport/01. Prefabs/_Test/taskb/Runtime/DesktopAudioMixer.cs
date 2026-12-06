using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public sealed class DesktopAudioMixer : MonoBehaviour
{
    public const string MasterParameter = "MasterVolume";
    public const string BgmParameter = "BGMVolume";
    public const string SfxParameter = "SFXVolume";
    public static DesktopAudioMixer Instance { get; private set; }
    public AudioMixer Mixer { get; private set; }
    public AudioMixerGroup BgmGroup { get; private set; }
    public AudioMixerGroup SfxGroup { get; private set; }
    public float Master { get; private set; }
    public float Bgm { get; private set; }
    public float Sfx { get; private set; }
    AudioSource musicSource, effectsSource;
    readonly HashSet<AudioClip> musicClips = new HashSet<AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    public static DesktopAudioMixer Ensure(AudioMixer mixer, AudioMixerGroup bgm, AudioMixerGroup sfx, AudioClip[] music)
    {
        if (!Instance)
        {
            var go = new GameObject("Audio_DesktopMixer");
            go.AddComponent<DesktopAudioMixer>();
        }
        Instance.Configure(mixer, bgm, sfx, music);
        return Instance;
    }
    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat("UmmaGgaturi.Audio.Master", 1));
        Bgm = Mathf.Clamp01(PlayerPrefs.GetFloat("UmmaGgaturi.Audio.BGM", 1));
        Sfx = Mathf.Clamp01(PlayerPrefs.GetFloat("UmmaGgaturi.Audio.SFX", 1));
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    void Configure(AudioMixer mixer, AudioMixerGroup bgm, AudioMixerGroup sfx, AudioClip[] music)
    {
        Mixer = mixer; BgmGroup = bgm; SfxGroup = sfx;
        if (music != null) foreach (var clip in music) if (clip) musicClips.Add(clip);
        if (!musicSource)
        {
            musicSource = gameObject.AddComponent<AudioSource>(); musicSource.playOnAwake = false; musicSource.loop = true;
            effectsSource = gameObject.AddComponent<AudioSource>(); effectsSource.playOnAwake = false;
        }
        musicSource.outputAudioMixerGroup = BgmGroup;
        effectsSource.outputAudioMixerGroup = SfxGroup;
    }
    void Start() { ApplyAll(); RouteUnassignedSources(); }
    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { RouteUnassignedSources(); }
    public void RouteUnassignedSources()
    {
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (source.outputAudioMixerGroup) continue;
            bool music = source.clip && musicClips.Contains(source.clip);
            source.outputAudioMixerGroup = music ? BgmGroup : SfxGroup;
        }
    }
    public static float ToDecibels(float value) => value <= .0001f ? -80 : Mathf.Clamp(20 * Mathf.Log10(value), -80, 0);
    public void ApplyAll()
    {
        if (!Mixer) return;
        Mixer.SetFloat(MasterParameter, ToDecibels(Master));
        Mixer.SetFloat(BgmParameter, ToDecibels(Bgm));
        Mixer.SetFloat(SfxParameter, ToDecibels(Sfx));
    }
    public void SetMaster(float value) { Master = Mathf.Clamp01(value); if (Mixer) Mixer.SetFloat(MasterParameter, ToDecibels(Master)); PlayerPrefs.SetFloat("UmmaGgaturi.Audio.Master", Master); }
    public void SetBgm(float value) { Bgm = Mathf.Clamp01(value); if (Mixer) Mixer.SetFloat(BgmParameter, ToDecibels(Bgm)); PlayerPrefs.SetFloat("UmmaGgaturi.Audio.BGM", Bgm); }
    public void SetSfx(float value) { Sfx = Mathf.Clamp01(value); if (Mixer) Mixer.SetFloat(SfxParameter, ToDecibels(Sfx)); PlayerPrefs.SetFloat("UmmaGgaturi.Audio.SFX", Sfx); }
    public void PlayBgm(AudioClip clip, float volume = 1)
    {
        if (!clip || !musicSource) return;
        musicSource.clip = clip; musicSource.volume = Mathf.Clamp01(volume); musicSource.Play();
    }
    public void StopBgm() { if (musicSource) musicSource.Stop(); }
    public void PlaySfx(AudioClip clip, float volume = 1) { if (clip && effectsSource) effectsSource.PlayOneShot(clip, Mathf.Clamp01(volume)); }
    public void Save() { PlayerPrefs.Save(); }
    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }
}
