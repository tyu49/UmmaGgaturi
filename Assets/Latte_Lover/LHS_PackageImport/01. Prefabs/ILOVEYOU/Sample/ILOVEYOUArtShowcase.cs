using System;
using UnityEngine;
using UnityEngine.UI;
using Latte_Lover.LHS_PackageImport._03._Scripts;

public sealed class ILOVEYOUArtShowcase : MonoBehaviour
{
    [Serializable]
    public class Preview
    {
        public EffectPlayer effect;
        public Vector3 origin;
        public bool moving;
        public float delay;
        [NonSerialized] public bool started;
    }
    public Camera previewCamera;
    public GameObject introCanvas;
    public ILOVEYOUIntroPresentation intro;
    public GameObject effectSheet;
    public Preview[] effects;
    public SpriteRenderer boss;
    public Image healthFill;
    public Image healthLag;
    public Font controlFont;
    public float repeatSeconds = 2.8f;
    float elapsed;
    bool sheet;

    void Start()
    {
        foreach (var entry in effects) { entry.effect.Initialize(fx => fx.ResetEffect()); entry.effect.ResetEffect(); }
        ShowIntro();
    }
    void Update()
    {
        previewCamera.orthographicSize = sheet ? Mathf.Max(10.4f, 17 / previewCamera.aspect) : Mathf.Max(5.15f, 8.5f / previewCamera.aspect);
        if (!sheet) return;
        elapsed += Time.deltaTime;
        foreach (var entry in effects)
        {
            float age = elapsed - entry.delay;
            if (age < 0) continue;
            if (!entry.started) { entry.effect.Play(entry.origin + (entry.moving ? Vector3.left * 2 : Vector3.zero), Quaternion.identity); entry.started = true; }
            if (!entry.moving || !entry.effect.gameObject.activeSelf) continue;
            float progress = Mathf.Clamp01(age / .95f);
            entry.effect.transform.position = entry.origin + new Vector3(Mathf.Lerp(-2, 2, progress), .12f * Mathf.Sin(progress * Mathf.PI * 2), 0);
            if (age > 1.05f)
            {
                foreach (var p in entry.effect.GetComponentsInChildren<ParticleSystem>()) p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                foreach (var t in entry.effect.GetComponentsInChildren<TrailRenderer>()) t.emitting = false;
            }
        }
        healthLag.fillAmount = Mathf.MoveTowards(healthLag.fillAmount, healthFill.fillAmount, Time.deltaTime * .3f);
        if (elapsed >= Mathf.Max(2, repeatSeconds)) ReplayEffects();
    }
    public void ShowIntro()
    {
        sheet = false; effectSheet.SetActive(false); introCanvas.SetActive(true); intro.PlayIntro();
    }
    public void ShowBattle()
    {
        sheet = false; effectSheet.SetActive(false); introCanvas.SetActive(true); intro.ShowBattleState();
    }
    public void ShowEffects()
    {
        sheet = true; introCanvas.SetActive(false); effectSheet.SetActive(true); ReplayEffects();
    }
    public void ReplayEffects()
    {
        elapsed = 0;
        foreach (var entry in effects) { entry.effect.ResetEffect(); entry.started = false; }
    }
    public void TestBossHit()
    {
        if (!sheet) ShowEffects();
        if (EffectManager.instance) EffectManager.instance.PlayHit(boss, .48f, new Vector2(.1f, .065f), 32, 3, false);
    }
    void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        var matrix = GUI.matrix; GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
        if (controlFont) GUI.skin.font = controlFont;
        GUI.skin.button.fontSize = 17; GUI.skin.label.fontSize = 17;
        GUI.Box(new Rect(12, 10, 1150, 48), "");
        GUI.Label(new Rect(26, 20, 270, 28), "ILOVEYOU / ART PREVIEW");
        if (GUI.Button(new Rect(310, 19, 150, 29), "Replay intro")) ShowIntro();
        if (GUI.Button(new Rect(472, 19, 150, 29), "Battle state")) ShowBattle();
        if (GUI.Button(new Rect(634, 19, 150, 29), "Effect sheet")) ShowEffects();
        if (GUI.Button(new Rect(796, 19, 170, 29), "Hit / 4 blinks")) TestBossHit();
        if (GUI.Button(new Rect(978, 19, 165, 29), "Health bar test"))
        {
            if (!sheet) ShowEffects();
            healthLag.fillAmount = healthFill.fillAmount;
            healthFill.fillAmount = healthFill.fillAmount > .8f ? .5f : healthFill.fillAmount > .3f ? .15f : 1;
        }
        GUI.matrix = matrix;
    }
}
