using System;
using UnityEngine;
using Latte_Lover.LHS_PackageImport._03._Scripts;

public sealed class CombatFXShowcase : MonoBehaviour
{
    [Serializable]
    public class Preview
    {
        public string title;
        public EffectPlayer effect;
        public Vector3 origin;
        public bool moving;
        public float travelSeconds = .75f;
    }

    public Preview[] previews;
    public Camera previewCamera;
    public RectTransform shakeTarget;
    public Font controlFont;
    public float repeatSeconds = 2.4f;
    public float shakeDuration = .35f;
    public Vector2 shakeStrength = new(18, 12);
    public float shakeFrequency = 28;
    public float shakeRotation = 1.5f;
    public bool unscaledShake = true;
    float elapsed;
    int focused = -1;
    bool shakeOptions;
    bool playing = true;
    bool initialized;
    Vector2 scroll;

    void Start()
    {
        foreach (var item in previews)
        {
            item.effect.Initialize(fx => fx.ResetEffect());
            item.effect.ResetEffect();
        }
        initialized = true;
        Replay();
    }

    void Update() => Tick(Time.deltaTime);

    void Tick(float delta)
    {
        if (!initialized) return;
        previewCamera.orthographicSize = focused < 0 ? Mathf.Max(12.5f, 19f / previewCamera.aspect) : 3.1f;
        previewCamera.transform.position = (focused < 0 ? Vector3.up * .6f : previews[focused].origin) + Vector3.back * 100;
        elapsed += delta;
        foreach (var item in previews)
        {
            if (!item.moving || !item.effect.gameObject.activeSelf) continue;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(.1f, item.travelSeconds));
            var pos = item.origin + new Vector3(Mathf.Lerp(-1.6f, 1.6f, progress), .25f * Mathf.Sin(progress * Mathf.PI * 2), 0);
            item.effect.transform.position = pos;
            item.effect.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(.25f * Mathf.PI * 2 * Mathf.Cos(progress * Mathf.PI * 2), 3.2f) * Mathf.Rad2Deg);
            if (elapsed > item.travelSeconds + .05f)
            {
                foreach (var particle in item.effect.GetComponentsInChildren<ParticleSystem>()) particle.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                foreach (var trail in item.effect.GetComponentsInChildren<TrailRenderer>()) trail.emitting = false;
            }
        }
        if (playing && elapsed >= Mathf.Max(1.8f, repeatSeconds)) Replay();
    }

    public void Replay()
    {
        if (!initialized) return;
        elapsed = 0;
        foreach (var item in previews)
        {
            item.effect.ResetEffect();
            var pos = item.origin + (item.moving ? Vector3.left * 1.6f : Vector3.zero);
            item.effect.Play(pos, Quaternion.identity);
        }
    }

    public void PlayUIHit()
    {
        if (EffectManager.instance)
            EffectManager.instance.PlayUIShake(shakeTarget, shakeDuration, shakeStrength, shakeFrequency, shakeRotation, unscaledShake);
    }

    void OnDisable()
    {
        if (EffectManager.instance && shakeTarget) EffectManager.instance.StopUIShake(shakeTarget);
    }

    void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
        float width = Screen.width / scale;
        if (controlFont) GUI.skin.font = controlFont;
        GUI.skin.button.fontSize = 16;
        GUI.skin.label.fontSize = 16;
        GUI.Box(new Rect(12, 10, width - 24, 102), "");
        GUI.Label(new Rect(25, 18, 400, 25), "COMBAT FX  /  20 PREFABS");
        if (GUI.Button(new Rect(360, 18, 130, 28), "Replay all")) Replay();
        if (GUI.Button(new Rect(500, 18, 130, 28), playing ? "Auto replay ON" : "Auto replay OFF")) playing = !playing;
        if (GUI.Button(new Rect(640, 18, 160, 28), "UI hit / shake")) PlayUIHit();
        if (GUI.Button(new Rect(810, 18, 140, 28), "Shake settings")) shakeOptions = !shakeOptions;
        if (GUI.Button(new Rect(960, 18, 130, 28), "Stop shake") && EffectManager.instance) EffectManager.instance.StopUIShake(shakeTarget);
        if (GUI.Button(new Rect(1100, 18, 140, 28), "Show all")) focused = -1;
        scroll = GUI.BeginScrollView(new Rect(25, 52, width - 50, 50), scroll, new Rect(0, 0, previews.Length * 170, 27));
        for (int i = 0; i < previews.Length; i++) if (GUI.Button(new Rect(i * 170, 0, 166, 24), previews[i].title)) { focused = i; Replay(); }
        GUI.EndScrollView();
        if (shakeOptions)
        {
            float x = width - 330;
            GUI.Box(new Rect(x, 106, 315, 220), "UI SHAKE PARAMETERS");
            shakeDuration = Slider(x, 140, "Duration", shakeDuration, .05f, 2f);
            shakeStrength.x = Slider(x, 174, "Strength X", shakeStrength.x, 0, 50);
            shakeStrength.y = Slider(x, 208, "Strength Y", shakeStrength.y, 0, 50);
            shakeFrequency = Slider(x, 242, "Frequency", shakeFrequency, 1, 60);
            shakeRotation = Slider(x, 276, "Rotation", shakeRotation, 0, 6);
        }
        GUI.matrix = old;
    }

    static float Slider(float x, float y, string label, float value, float min, float max)
    {
        GUI.Label(new Rect(x + 12, y, 145, 26), label + "  " + value.ToString("0.00"));
        return GUI.HorizontalSlider(new Rect(x + 158, y + 8, 142, 20), value, min, max);
    }
}
