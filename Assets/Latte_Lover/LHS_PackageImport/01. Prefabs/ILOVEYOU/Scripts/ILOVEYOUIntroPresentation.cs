using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public sealed class ILOVEYOUIntroPresentation : MonoBehaviour
{
    public bool playOnEnable;
    [Min(0)] public float quietSeconds = .7f;
    [Min(.1f)] public float messageSeconds = 3f;
    [Min(.1f)] public float textCorruptionSeconds = 1.6f;
    [Min(.1f)] public float uiCorruptionSeconds = 2f;
    [Min(.1f)] public float revealSeconds = .9f;
    public bool useUnscaledTime = true;
    public RectTransform messageStream;
    public RectTransform messageViewport;
    public GameObject[] messageRows;
    public TMP_Text[] messageTexts;
    public CanvasGroup history;
    public CanvasGroup battleCast;
    public CanvasGroup battleSurface;
    public RectTransform inputPanel;
    public RectTransform sendButton;
    public TMP_Text inputText;
    public Image portrait;
    public Image[] corruptedGraphics;
    public Material corruptionMaterial;
    public UnityEvent onCompleted;
    Vector2 streamBase, inputBase, sendBase;
    Color portraitBase;
    Vector2[] textPositions;
    Material[] originalMaterials, runtimeMaterials;
    bool cached, playing;
    float elapsed;

    public float Duration => quietSeconds + messageSeconds + textCorruptionSeconds + uiCorruptionSeconds + revealSeconds;
    public bool IsPlaying => playing;

    void OnEnable() { if (playOnEnable) PlayIntro(); }
    void Update()
    {
        if (!playing) return;
        elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        Evaluate(elapsed);
        if (elapsed >= Duration) { playing = false; onCompleted?.Invoke(); }
    }

    void Cache()
    {
        if (cached) return;
        streamBase = messageStream.anchoredPosition;
        inputBase = inputPanel.anchoredPosition;
        sendBase = sendButton.anchoredPosition;
        portraitBase = portrait.color;
        textPositions = new Vector2[messageTexts.Length];
        for (int i = 0; i < messageTexts.Length; i++) textPositions[i] = messageTexts[i].rectTransform.anchoredPosition;
        originalMaterials = new Material[corruptedGraphics.Length];
        runtimeMaterials = new Material[corruptedGraphics.Length];
        for (int i = 0; i < corruptedGraphics.Length; i++)
        {
            if (!corruptedGraphics[i]) continue;
            originalMaterials[i] = corruptedGraphics[i].material;
            runtimeMaterials[i] = new Material(corruptionMaterial) { name = "Material_IntroCorruption_" + i, hideFlags = HideFlags.DontSave };
            runtimeMaterials[i].SetFloat("_Seed", i * 1.37f);
            corruptedGraphics[i].material = runtimeMaterials[i];
        }
        cached = true;
    }

    [ContextMenu("Play Intro")]
    public void PlayIntro()
    {
        Cache();
        elapsed = 0;
        playing = true;
        Evaluate(0);
    }

    [ContextMenu("Show Battle State")]
    public void ShowBattleState()
    {
        playing = false;
        elapsed = Duration;
        Evaluate(elapsed);
    }

    [ContextMenu("Reset Presentation")]
    public void ResetPresentation()
    {
        playing = false;
        elapsed = 0;
        Evaluate(0);
    }

    public void Evaluate(float seconds)
    {
        Cache();
        float messageStart = quietSeconds;
        float corruptionStart = messageStart + messageSeconds;
        float collapseStart = corruptionStart + textCorruptionSeconds;
        float revealStart = collapseStart + uiCorruptionSeconds;
        float write = Mathf.Clamp01((seconds - messageStart) / Mathf.Max(.1f, messageSeconds));
        float corruption = Mathf.Clamp01((seconds - corruptionStart) / Mathf.Max(.1f, textCorruptionSeconds));
        float collapse = Mathf.Clamp01((seconds - collapseStart) / Mathf.Max(.1f, uiCorruptionSeconds));
        float reveal = Mathf.SmoothStep(0, 1, Mathf.Clamp01((seconds - revealStart) / Mathf.Max(.1f, revealSeconds)));
        int count = Mathf.Min(messageRows.Length, Mathf.FloorToInt(write * messageRows.Length));
        for (int i = 0; i < messageRows.Length; i++) messageRows[i].SetActive(i < count);
        float scroll = Mathf.Max(0, count * 64 - messageViewport.rect.height + 14);
        messageStream.anchoredPosition = streamBase + Vector2.up * scroll;
        for (int i = 0; i < messageTexts.Length; i++)
        {
            var text = messageTexts[i];
            text.text = corruption > .4f && i % 3 == 1 ? "I L0V3 Y0U" : "사랑해";
            text.color = Color.Lerp(new Color(.26f, .12f, .22f), new Color(.9f, .025f, .18f), corruption);
            float tear = Mathf.Floor(seconds * 13 + i * .7f) % 5 == 0 ? 1 : 0;
            text.rectTransform.anchoredPosition = textPositions[i] + Vector2.right * Mathf.Sin(i * 3 + seconds * 19) * corruption * 5 * tear;
        }
        history.alpha = 1 - Mathf.SmoothStep(0, 1, collapse);
        battleSurface.alpha = Mathf.SmoothStep(0, 1, collapse);
        battleCast.alpha = reveal;
        inputPanel.anchoredPosition = inputBase + new Vector2(Mathf.Sin(seconds * 36), Mathf.Cos(seconds * 43)) * collapse * (1 - reveal) * 7;
        sendButton.anchoredPosition = sendBase + new Vector2(Mathf.Sin(seconds * 41 + 2), Mathf.Sin(seconds * 37)) * collapse * (1 - reveal) * 9;
        inputText.text = seconds < corruptionStart ? "메시지를 입력하세요..." : "LOVE-LETTER-FOR-YOU.TXT.vbs";
        inputText.color = Color.Lerp(new Color(.45f, .42f, .47f), new Color(.7f, .02f, .16f), corruption);
        portrait.color = Color.Lerp(portraitBase, new Color(.95f, .06f, .22f, portraitBase.a), Mathf.Clamp01(collapse * 3));
        float damage = Mathf.Clamp01(corruption * .25f + collapse * .75f) * (1 - reveal * .45f);
        foreach (var material in runtimeMaterials) if (material) material.SetFloat("_Damage", damage);
    }

    void OnDisable() { if (cached) ResetPresentation(); }
    void OnDestroy()
    {
        if (!cached) return;
        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            if (corruptedGraphics[i]) corruptedGraphics[i].material = originalMaterials[i];
            if (!runtimeMaterials[i]) continue;
            if (Application.isPlaying) Destroy(runtimeMaterials[i]); else DestroyImmediate(runtimeMaterials[i]);
        }
    }
}
