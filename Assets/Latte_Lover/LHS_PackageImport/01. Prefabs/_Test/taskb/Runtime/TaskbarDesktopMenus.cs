using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public sealed class TaskbarDesktopMenus : MonoBehaviour
{
    public Button startButton;
    public Button volumeButton;
    public GameObject startMenu;
    public GameObject volumeWindow;
    public Button shutdownButton;
    public Button standbyButton;
    public Button startCloseButton;
    public Button volumeCloseButton;
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;
    public TMP_Text masterValue;
    public TMP_Text bgmValue;
    public TMP_Text sfxValue;
    public AudioMixer mixer;
    public AudioMixerGroup bgmGroup;
    public AudioMixerGroup sfxGroup;
    public AudioClip[] musicClips;
    public AudioClip clickSound;
    public UnityEvent onStandby = new UnityEvent();
    DesktopAudioMixer audioSettings;
    Canvas canvas;
    bool ready;
    int openedFrame;

    void Awake()
    {
#if ENABLE_INPUT_SYSTEM
        var events = EventSystem.current ? EventSystem.current : FindFirstObjectByType<EventSystem>();
        if (!events) events = new GameObject("EventSystem_Desktop", typeof(EventSystem)).GetComponent<EventSystem>();
        var legacy = events.GetComponent<StandaloneInputModule>(); if (legacy) legacy.enabled = false;
        if (!events.GetComponent<InputSystemUIInputModule>()) events.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#endif
        audioSettings = DesktopAudioMixer.Ensure(mixer, bgmGroup, sfxGroup, musicClips);
        canvas = GetComponentInParent<Canvas>();
        startMenu.SetActive(false); volumeWindow.SetActive(false);
    }
    void Start()
    {
        SyncSliders();
        if (startButton) startButton.onClick.AddListener(ToggleStartMenu);
        if (volumeButton) volumeButton.onClick.AddListener(ToggleVolumeWindow);
        shutdownButton.onClick.AddListener(Shutdown);
        standbyButton.onClick.AddListener(Standby);
        startCloseButton.onClick.AddListener(CloseMenus);
        volumeCloseButton.onClick.AddListener(CloseMenus);
        masterSlider.onValueChanged.AddListener(SetMaster);
        bgmSlider.onValueChanged.AddListener(SetBgm);
        sfxSlider.onValueChanged.AddListener(SetSfx);
        ready = true;
    }
    void Update()
    {
        bool windows = false, escape = false, pointerDown = false;
        Vector2 pointer = default;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            windows = Keyboard.current.leftMetaKey.wasPressedThisFrame || Keyboard.current.rightMetaKey.wasPressedThisFrame;
            escape = Keyboard.current.escapeKey.wasPressedThisFrame;
        }
        if (Mouse.current != null) { pointerDown = Mouse.current.leftButton.wasPressedThisFrame; pointer = Mouse.current.position.ReadValue(); }
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) { pointerDown = true; pointer = Touchscreen.current.primaryTouch.position.ReadValue(); }
#elif ENABLE_LEGACY_INPUT_MANAGER
        windows = Input.GetKeyDown(KeyCode.LeftWindows) || Input.GetKeyDown(KeyCode.RightWindows);
        escape = Input.GetKeyDown(KeyCode.Escape); pointerDown = Input.GetMouseButtonDown(0); pointer = Input.mousePosition;
#endif
        if (windows) ToggleStartMenu();
        if (escape) CloseMenus();
        if (!pointerDown || Time.frameCount == openedFrame) return;
        if (!startMenu.activeSelf && !volumeWindow.activeSelf) return;
        if (Contains(startMenu, pointer) || Contains(volumeWindow, pointer) || startButton && Contains(startButton.gameObject, pointer) || volumeButton && Contains(volumeButton.gameObject, pointer)) return;
        CloseMenus();
    }
    bool Contains(GameObject go, Vector2 point)
    {
        if (!go || !go.activeInHierarchy) return false;
        Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(go.GetComponent<RectTransform>(), point, camera);
    }
    void Click() { if (audioSettings) audioSettings.PlaySfx(clickSound, .35f); }
    public void ToggleStartMenu()
    {
        bool open = !startMenu.activeSelf; CloseMenus(); startMenu.SetActive(open); openedFrame = Time.frameCount;
        if (open) startMenu.transform.SetAsLastSibling(); Click();
    }
    public void ToggleVolumeWindow()
    {
        bool open = !volumeWindow.activeSelf; CloseMenus(); SyncSliders(); volumeWindow.SetActive(open); openedFrame = Time.frameCount;
        if (open) volumeWindow.transform.SetAsLastSibling(); Click();
    }
    public void CloseMenus()
    {
        startMenu.SetActive(false); volumeWindow.SetActive(false);
        if (audioSettings) audioSettings.Save();
    }
    public void Standby() { CloseMenus(); Click(); onStandby.Invoke(); }
    public void Shutdown()
    {
        CloseMenus();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void SyncSliders()
    {
        if (!audioSettings) return;
        masterSlider.SetValueWithoutNotify(audioSettings.Master); bgmSlider.SetValueWithoutNotify(audioSettings.Bgm); sfxSlider.SetValueWithoutNotify(audioSettings.Sfx);
        Percent(masterValue, audioSettings.Master); Percent(bgmValue, audioSettings.Bgm); Percent(sfxValue, audioSettings.Sfx);
    }
    static void Percent(TMP_Text label, float value) { if (label) label.text = Mathf.RoundToInt(value * 100) + "%"; }
    public void SetMaster(float value) { audioSettings.SetMaster(value); Percent(masterValue, value); }
    public void SetBgm(float value) { audioSettings.SetBgm(value); Percent(bgmValue, value); }
    public void SetSfx(float value) { audioSettings.SetSfx(value); Percent(sfxValue, value); }
    void OnDisable() { if (ready) CloseMenus(); }
    void OnDestroy()
    {
        if (!ready) return;
        if (startButton) startButton.onClick.RemoveListener(ToggleStartMenu);
        if (volumeButton) volumeButton.onClick.RemoveListener(ToggleVolumeWindow);
        shutdownButton.onClick.RemoveListener(Shutdown); standbyButton.onClick.RemoveListener(Standby);
        startCloseButton.onClick.RemoveListener(CloseMenus); volumeCloseButton.onClick.RemoveListener(CloseMenus);
        masterSlider.onValueChanged.RemoveListener(SetMaster); bgmSlider.onValueChanged.RemoveListener(SetBgm); sfxSlider.onValueChanged.RemoveListener(SetSfx);
    }
}
