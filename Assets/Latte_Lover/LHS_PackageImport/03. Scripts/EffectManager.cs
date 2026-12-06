using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PrimeTween;
namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public class EffectManager : MonoBehaviour
    {
        public static EffectManager instance { get; private set; }
        
        private void Awake()
        {
            if (instance == null) instance = this;
            else { Destroy(gameObject); return; }
            DontDestroyOnLoad(gameObject);

            ResetPixel();
        }


        #region Pixelize
        
        [SerializeField] private Material PixelizeMat; //Mtrl_PixelizeFullScreen 고정
        private Tween _pixelTween;
        private int CurrentPixelCount;
        
        private static readonly int _PixelCount = Shader.PropertyToID("_PixelCount"); //만지지마!!!!!!!!!!!!!!!!

        public void SetPixel(int value) //화면 픽셀수 원하는 픽셀수만큼으로 변경
        {
            if(_pixelTween.isAlive)
                _pixelTween.Stop();
            CurrentPixelCount = value;
            if (PixelizeMat) PixelizeMat.SetInt(_PixelCount,CurrentPixelCount);
        }

        public void ResetPixel() //기본 해상도로 초기화
        {
            if(_pixelTween.isAlive)
                _pixelTween.Stop();
            CurrentPixelCount = 3840;
            if (PixelizeMat) PixelizeMat.SetInt(_PixelCount, CurrentPixelCount);
        }
        
        public void PixelLerp(int EndPixel,float duration) // EndPixel값으로 점점 픽셀수 변함
        {
            CurrentPixelCount = EndPixel;
            PixelFade(CurrentPixelCount,duration);
        }
        private void PixelFade(int target, float duration) //내부 로직임
        {
            CurrentPixelCount = target;
            _pixelTween.Stop();
            _pixelTween = Tween.Custom(
                startValue: PixelizeMat.GetFloat(_PixelCount),
                endValue: target,
                duration: duration,
                onValueChange: value => PixelizeMat.SetFloat(_PixelCount, value),
                ease: Ease.OutSine );
        }
        

        #endregion
        //화면 픽셀화 로직

        #region Jansang

//지정 시간만큼 잔상 나옴
        public void PlayAfterImage(SpriteRenderer target, float interval, float duration,float afterImageLifetime, Color color, float alpha) //정한 초만큼 잔상 출력
        {
            if (target == null || interval <= 0f || duration <= 0f || afterImageLifetime <= 0f) return;

            StartCoroutine(AfterImageRoutine(target, interval, duration, color, alpha, afterImageLifetime));
        }

        private IEnumerator AfterImageRoutine(SpriteRenderer target, float interval, float duration, Color color,
            float alpha, float afterImageLifetime) //내부 로직임
        {
            float elapsed = 0f;
            WaitForSeconds wait = new WaitForSeconds(interval);

            while (elapsed < duration && target != null)
            {
                CreateAfterImage(target, color, alpha, afterImageLifetime);

                yield return wait;
                elapsed += interval;
            }
        }

        private void CreateAfterImage(SpriteRenderer target, Color color, float alpha, float fadeDuration) //내부 로직 2
        {
            GameObject ghost = new GameObject("AfterImage");

            ghost.transform.SetPositionAndRotation(target.transform.position, target.transform.rotation);
            ghost.transform.localScale = target.transform.lossyScale;

            SpriteRenderer renderer = ghost.AddComponent<SpriteRenderer>();

            renderer.sprite = target.sprite;
            renderer.flipX = target.flipX;
            renderer.flipY = target.flipY;
            renderer.sortingLayerID = target.sortingLayerID;
            renderer.sortingOrder = target.sortingOrder - 1;

            color.a = Mathf.Clamp01(alpha);
            renderer.color = color;

            StartCoroutine(FadeAfterImage(renderer, fadeDuration));
        }

        private IEnumerator FadeAfterImage(SpriteRenderer renderer, float duration) //내부로직3
        {
            Color color = renderer.color;
            float startAlpha = color.a;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                color.a = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration));
                renderer.color = color;

                yield return null;
            }

            Destroy(renderer.gameObject);
        }


//껐다켰다하는거
        private readonly Dictionary<SpriteRenderer, Coroutine> _afterImageCoroutines = new();

        public void StartAfterImage(SpriteRenderer target, float interval, float afterImageLifetime, Color color, float alpha) //잔상 출력되는거 on함
        {
            if (target == null || interval <= 0f || afterImageLifetime <= 0f) return;
            if (_afterImageCoroutines.ContainsKey(target)) return;

            Coroutine coroutine =
                StartCoroutine(ToggleAfterImageRoutine(target, interval, color, alpha, afterImageLifetime));

            _afterImageCoroutines.Add(target, coroutine);
        }

        public void StopAfterImage(SpriteRenderer target) //잔상 출력되는거 끔
        {
            if (ReferenceEquals(target, null)) return;
            if (!_afterImageCoroutines.TryGetValue(target, out Coroutine coroutine)) return;

            if (coroutine != null)
                StopCoroutine(coroutine);

            _afterImageCoroutines.Remove(target);
        }

        private IEnumerator ToggleAfterImageRoutine(SpriteRenderer target, float interval, Color color, float alpha,
            float afterImageLifetime)
        {
            WaitForSeconds wait = new WaitForSeconds(interval);

            while (target != null)
            {
                CreateAfterImage(target, color, alpha, afterImageLifetime);
                yield return wait;
            }

            _afterImageCoroutines.Remove(target);
        }

        #endregion
        //잔상효과 로직
        
        
        #region Flash

        public enum FlashMode
        {
            InstantFade,
            SmoothFade
        }
        
        private sealed class FlashState
        {
            public Coroutine Coroutine;
            public Color OriginalColor;
        }

        private readonly Dictionary<SpriteRenderer, FlashState> _flashStates = new();

        public void PlayFlash(SpriteRenderer target, Color flashColor, int flashCount, float flashInterval,
            float flashDuration, FlashMode flashMode) //해당 스프라이트 몇초,몇번씩 섬광효과줄지 정함
        {
            if (target == null || flashCount <= 0 || flashInterval < 0f || flashDuration <= 0f) return;

            Color originalColor = target.color;

            if (_flashStates.TryGetValue(target, out FlashState previous))
            {
                StopCoroutine(previous.Coroutine);
                originalColor = previous.OriginalColor;
                target.color = originalColor;
                _flashStates.Remove(target);
            }

            FlashState state = new FlashState
            {
                OriginalColor = originalColor
            };

            _flashStates.Add(target, state);

            state.Coroutine = StartCoroutine(
                FlashRoutine(target, flashColor, flashCount, flashInterval, flashDuration, flashMode, state)
            );
        }

        private IEnumerator FlashRoutine(SpriteRenderer target, Color flashColor, int flashCount, float flashInterval,
            float flashDuration, FlashMode flashMode, FlashState state)
        {
            Color originalColor = state.OriginalColor;
            flashColor.a = originalColor.a;

            for (int i = 0; i < flashCount; i++)
            {
                float elapsed = 0f;

                while (elapsed < flashDuration)
                {
                    if (target == null)
                    {
                        _flashStates.Remove(target);
                        yield break;
                    }

                    float progress = Mathf.Clamp01(elapsed / flashDuration);
                    float intensity;

                    if (flashMode == FlashMode.InstantFade)
                    {
                        intensity = Mathf.SmoothStep(1f, 0f, progress);
                    }
                    else
                    {
                        intensity = progress < 0.5f
                            ? Mathf.SmoothStep(0f, 1f, progress * 2f)
                            : Mathf.SmoothStep(1f, 0f, (progress - 0.5f) * 2f);
                    }

                    MaterialPropertyBlock block = new MaterialPropertyBlock();

                    target.GetPropertyBlock(block);
                    block.SetFloat("_FlashAmount", intensity);
                    block.SetColor("_FlashColor", flashColor);
                    target.SetPropertyBlock(block);

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                if (target == null)
                {
                    _flashStates.Remove(target);
                    yield break;
                }

                target.color = originalColor;

                if (i < flashCount - 1 && flashInterval > 0f)
                {
                    yield return new WaitForSeconds(flashInterval);
                }
            }

            _flashStates.Remove(target);
        }

        #endregion
        //섬광효과 로직

        
        #region  screen inverse

        private Shader screenInvertShader;
        private bool invertUseUnscaledTime;

        private Canvas _invertCanvas;
        private Material _invertMaterial;
        private float _invertAmount, _invertStart, _invertTarget, _invertElapsed;
        private float _invertIn, _invertHold, _invertOut;
        private bool _invertPlaying, _invertReleasing;
        private static readonly int InvertAmountId = Shader.PropertyToID("_Amount");
        public float ScreenInvertAmount => _invertAmount;
        public bool IsScreenInvertPlaying => _invertPlaying;

        public void PlayScreenInvert(float fadeInSeconds, float holdSeconds, float fadeOutSeconds, float strength, bool useUnscaledTime) // 색반전 on
        {
            if (!EnsureScreenInvertOverlay()) return;
            invertUseUnscaledTime = useUnscaledTime;
            _invertStart = _invertAmount;
            _invertTarget = Mathf.Clamp01(strength);
            _invertIn = Mathf.Max(0, fadeInSeconds);
            _invertHold = Mathf.Max(0, holdSeconds);
            _invertOut = Mathf.Max(0, fadeOutSeconds);
            _invertElapsed = 0;
            _invertReleasing = false;
            _invertPlaying = true;
            AdvanceScreenInvert(0);
        }

        public void StopScreenInvert(float fadeOutSeconds) //색반전 off
        {
            _invertStart = _invertAmount;
            _invertOut = Mathf.Max(0, fadeOutSeconds);
            _invertElapsed = 0;
            _invertReleasing = true;
            _invertPlaying = true;
            AdvanceScreenInvert(0);
        }

        public void ResetScreenInvert()
        {
            _invertPlaying = false;
            _invertReleasing = false;
            ApplyScreenInvertAmount(0);
        }

        public void SetScreenInvertAmount(float amount)
        {
            if (!EnsureScreenInvertOverlay()) return;
            _invertPlaying = false;
            ApplyScreenInvertAmount(Mathf.Clamp01(amount));
        }

        private void Update()
        {
            RestoreUIShakeFrame();
            RestoreHitFrame();
            if (_invertPlaying)
                AdvanceScreenInvert(invertUseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        private void AdvanceScreenInvert(float deltaTime)
        {
            _invertElapsed += Mathf.Max(0, deltaTime);
            if (_invertReleasing)
            {
                float t = _invertOut <= 0 ? 1 : Mathf.Clamp01(_invertElapsed / _invertOut);
                ApplyScreenInvertAmount(Mathf.Lerp(_invertStart, 0, Mathf.SmoothStep(0, 1, t)));
                if (t >= 1) ResetScreenInvert();
                return;
            }
            if (_invertElapsed < _invertIn)
            {
                ApplyScreenInvertAmount(Mathf.Lerp(_invertStart, _invertTarget, Mathf.SmoothStep(0, 1, _invertElapsed / _invertIn)));
                return;
            }
            if (_invertElapsed < _invertIn + _invertHold)
            {
                ApplyScreenInvertAmount(_invertTarget);
                return;
            }
            float release = _invertOut <= 0 ? 1 : Mathf.Clamp01((_invertElapsed - _invertIn - _invertHold) / _invertOut);
            ApplyScreenInvertAmount(Mathf.Lerp(_invertTarget, 0, Mathf.SmoothStep(0, 1, release)));
            if (release >= 1) ResetScreenInvert();
        }

        private bool EnsureScreenInvertOverlay()
        {
            if (_invertMaterial && _invertCanvas) return true;
            if (!screenInvertShader)
                screenInvertShader = Resources.Load<Shader>("DesktopKit/ScreenColorInvert");
            if (!screenInvertShader)
            {
                Debug.LogError("ScreenColorInvert shader is missing from Test/Resources/DesktopKit.", this);
                return false;
            }
            _invertMaterial = new Material(screenInvertShader) { name = "Material_ScreenInvert_Runtime", hideFlags = HideFlags.DontSave };
            var root = new GameObject("Canvas_ScreenInvert", typeof(RectTransform), typeof(Canvas));
            root.layer = 5;
            root.transform.SetParent(transform, false);
            _invertCanvas = root.GetComponent<Canvas>();
            _invertCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _invertCanvas.sortingOrder = 32760;
            _invertCanvas.overrideSorting = true;
            var overlay = new GameObject("Background_ScreenInvert", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            overlay.layer = 5;
            overlay.transform.SetParent(root.transform, false);
            var rect = overlay.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = overlay.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.material = _invertMaterial;
            ApplyScreenInvertAmount(_invertAmount);
            return true;
        }

        private void ApplyScreenInvertAmount(float amount)
        {
            _invertAmount = Mathf.Clamp01(amount);
            if (_invertMaterial) _invertMaterial.SetFloat(InvertAmountId, _invertAmount);
            if (_invertCanvas) _invertCanvas.enabled = _invertAmount > 0;
        }

        private void OnDisable() { ResetScreenInvert(); StopAllUIShakes(); StopAllHits(); }

        private void DisposeScreenEffects()
        {
            ResetScreenInvert();
            if (_invertCanvas)
            {
                if (Application.isPlaying) Destroy(_invertCanvas.gameObject);
                else DestroyImmediate(_invertCanvas.gameObject);
            }
            if (_invertMaterial)
            {
                if (Application.isPlaying) Destroy(_invertMaterial);
                else DestroyImmediate(_invertMaterial);
            }
        }

        #endregion
        //색반전 로직



        #region UIShake
        private sealed class UIShakeState
        {
            public RectTransform Target;
            public Vector2 Strength, BasePosition, AppliedPosition;
            public Quaternion BaseRotation, AppliedRotation;
            public float Duration, Elapsed, Frequency, Rotation, Seed;
            public bool Unscaled, Applied;
        }

        private readonly Dictionary<RectTransform, UIShakeState> _uiShakes = new();
        private readonly List<RectTransform> _uiShakeFinished = new();

        public void PlayUIShake(RectTransform target, float duration, Vector2 strength, float frequency, float rotationDegrees, bool useUnscaledTime)
        {
            if (!target) return;
            StopUIShake(target);
            if (duration <= 0f || float.IsNaN(duration) || float.IsInfinity(duration)) return;
            if (float.IsNaN(strength.x) || float.IsInfinity(strength.x) || float.IsNaN(strength.y) || float.IsInfinity(strength.y)) return;
            if (float.IsNaN(frequency) || float.IsInfinity(frequency) || float.IsNaN(rotationDegrees) || float.IsInfinity(rotationDegrees)) return;
            _uiShakes[target] = new UIShakeState
            {
                Target = target, Duration = duration,
                Strength = new Vector2(Mathf.Abs(strength.x), Mathf.Abs(strength.y)),
                Frequency = Mathf.Max(0.01f, frequency), Rotation = Mathf.Abs(rotationDegrees),
                Unscaled = useUnscaledTime, Seed = UnityEngine.Random.Range(0f, 100f)
            };
        }

        public void StopUIShake(RectTransform target)
        {
            if (ReferenceEquals(target, null) || !_uiShakes.TryGetValue(target, out var state)) return;
            RestoreUIShake(state);
            _uiShakes.Remove(target);
        }

        public void StopAllUIShakes()
        {
            foreach (var state in _uiShakes.Values) RestoreUIShake(state);
            _uiShakes.Clear();
        }

        private void RestoreUIShake(UIShakeState state)
        {
            if (!state.Target || !state.Applied) return;
            if ((state.Target.anchoredPosition - state.AppliedPosition).sqrMagnitude < 0.000001f)
                state.Target.anchoredPosition = state.BasePosition;
            if (Quaternion.Angle(state.Target.localRotation, state.AppliedRotation) < 0.0001f)
                state.Target.localRotation = state.BaseRotation;
            state.Applied = false;
        }

        private void RestoreUIShakeFrame()
        {
            foreach (var state in _uiShakes.Values) RestoreUIShake(state);
        }

        private void AdvanceUIShakes(float scaledDelta, float unscaledDelta)
        {
            _uiShakeFinished.Clear();
            foreach (var item in _uiShakes)
            {
                var s = item.Value;
                RestoreUIShake(s);
                s.Elapsed += Mathf.Max(0f, s.Unscaled ? unscaledDelta : scaledDelta);
                if (!s.Target || s.Elapsed >= s.Duration)
                {
                    _uiShakeFinished.Add(item.Key);
                    continue;
                }
                float envelope = Mathf.Pow(1f - Mathf.Clamp01(s.Elapsed / s.Duration), 2f);
                float phase = s.Elapsed * s.Frequency;
                float x = Mathf.Sin(phase * Mathf.PI * 2f + 1.1f) * (0.6f + Mathf.PerlinNoise(s.Seed, phase) * 0.4f);
                float y = Mathf.Sin(phase * Mathf.PI * 2.7f + 2.2f) * (0.6f + Mathf.PerlinNoise(phase, s.Seed) * 0.4f);
                float z = Mathf.Sin(phase * Mathf.PI * 1.7f + 0.7f);
                s.BasePosition = s.Target.anchoredPosition;
                s.BaseRotation = s.Target.localRotation;
                s.AppliedPosition = s.BasePosition + Vector2.Scale(new Vector2(x, y), s.Strength) * envelope;
                s.AppliedRotation = s.BaseRotation * Quaternion.Euler(0f, 0f, z * s.Rotation * envelope);
                s.Target.anchoredPosition = s.AppliedPosition;
                s.Target.localRotation = s.AppliedRotation;
                s.Applied = true;
            }
            foreach (var target in _uiShakeFinished) _uiShakes.Remove(target);
        }

        private void LateUpdate()
        {
            AdvanceUIShakes(Time.deltaTime, Time.unscaledDeltaTime);
            AdvanceHits(Time.deltaTime, Time.unscaledDeltaTime);
        }
        #endregion

        private sealed class HitState
        {
            public Transform Target;
            public SpriteRenderer[] Renderers;
            public Color[] Colors, AppliedColors;
            public bool[] HiddenStates, AppliedHiddenStates;
            public Vector3 BasePosition, AppliedPosition;
            public Quaternion BaseRotation, AppliedRotation;
            public Vector2 Strength;
            public float Duration, Elapsed, Frequency, Rotation;
            public float BlinkElapsed;
            public int BlinkPhase;
            public bool Unscaled, Applied, BlinkStarted;
        }

        private readonly Dictionary<Transform, HitState> _hits = new();
        private readonly List<Transform> _hitFinished = new();

        public void PlayHit(GameObject target, float duration, Vector2 strength, float frequency = 32f,
            float rotationDegrees = 3f, bool useUnscaledTime = false)
        {
            if (!target) return;
            StartHit(target.transform, target.GetComponentsInChildren<SpriteRenderer>(true), duration, strength,
                frequency, rotationDegrees, useUnscaledTime);
        }

        public void PlayHit(SpriteRenderer target, float duration, Vector2 strength, float frequency = 32f,
            float rotationDegrees = 3f, bool useUnscaledTime = false)
        {
            if (!target) return;
            StartHit(target.transform, new[] { target }, duration, strength, frequency, rotationDegrees, useUnscaledTime);
        }

        private void StartHit(Transform target, SpriteRenderer[] renderers, float duration, Vector2 strength,
            float frequency, float rotationDegrees, bool unscaled)
        {
            StopHit(target);
            if (renderers.Length == 0 || duration <= 0f || float.IsNaN(duration) || float.IsInfinity(duration)) return;
            if (float.IsNaN(strength.x) || float.IsInfinity(strength.x) || float.IsNaN(strength.y) || float.IsInfinity(strength.y)) return;
            if (float.IsNaN(frequency) || float.IsInfinity(frequency) || float.IsNaN(rotationDegrees) || float.IsInfinity(rotationDegrees)) return;
            _hits[target] = new HitState
            {
                Target = target, Renderers = renderers, Colors = new Color[renderers.Length],
                AppliedColors = new Color[renderers.Length], Duration = duration,
                HiddenStates = new bool[renderers.Length], AppliedHiddenStates = new bool[renderers.Length],
                Strength = new Vector2(Mathf.Abs(strength.x), Mathf.Abs(strength.y)),
                Frequency = Mathf.Max(.01f, frequency), Rotation = Mathf.Abs(rotationDegrees), Unscaled = unscaled
            };
        }

        public void StopHit(Transform target)
        {
            if (ReferenceEquals(target, null) || !_hits.TryGetValue(target, out var state)) return;
            RestoreHit(state);
            _hits.Remove(target);
        }

        public void StopAllHits()
        {
            foreach (var state in _hits.Values) RestoreHit(state);
            _hits.Clear();
        }

        private static void RestoreHit(HitState state)
        {
            if (!state.Applied) return;
            if (state.Target)
            {
                if ((state.Target.localPosition - state.AppliedPosition).sqrMagnitude < .000001f)
                    state.Target.localPosition = state.BasePosition;
                if (Quaternion.Angle(state.Target.localRotation, state.AppliedRotation) < .0001f)
                    state.Target.localRotation = state.BaseRotation;
            }
            for (int i = 0; i < state.Renderers.Length; i++)
            {
                if (!state.Renderers[i]) continue;
                if (state.Renderers[i].color == state.AppliedColors[i]) state.Renderers[i].color = state.Colors[i];
                if (state.Renderers[i].forceRenderingOff == state.AppliedHiddenStates[i]) state.Renderers[i].forceRenderingOff = state.HiddenStates[i];
            }
            state.Applied = false;
        }

        private void RestoreHitFrame()
        {
            foreach (var state in _hits.Values) RestoreHit(state);
        }

        private void AdvanceHits(float scaledDelta, float unscaledDelta)
        {
            _hitFinished.Clear();
            foreach (var pair in _hits)
            {
                var state = pair.Value;
                RestoreHit(state);
                float delta = Mathf.Max(0, state.Unscaled ? unscaledDelta : scaledDelta);
                state.Elapsed += delta;
                float segment = state.Duration / 8;
                if (state.BlinkStarted)
                {
                    state.BlinkElapsed += delta;
                    if (state.BlinkElapsed >= segment) { state.BlinkElapsed -= segment; state.BlinkPhase++; }
                }
                else state.BlinkStarted = true;
                if (!state.Target || !state.Target.gameObject.activeInHierarchy || state.BlinkPhase >= 8)
                {
                    _hitFinished.Add(pair.Key);
                    continue;
                }
                float progress = (state.BlinkPhase + Mathf.Clamp01(state.BlinkElapsed / segment)) / 8;
                float envelope = (1 - progress) * (1 - progress);
                float phase = state.Elapsed * state.Frequency * Mathf.PI * 2;
                state.BasePosition = state.Target.localPosition;
                state.BaseRotation = state.Target.localRotation;
                state.AppliedPosition = state.BasePosition + new Vector3(Mathf.Sin(phase + 1.1f) * state.Strength.x,
                    Mathf.Sin(phase * 1.31f + 2.2f) * state.Strength.y, 0) * envelope;
                state.AppliedRotation = state.BaseRotation * Quaternion.Euler(0, 0, Mathf.Sin(phase * .83f) * state.Rotation * envelope);
                state.Target.localPosition = state.AppliedPosition;
                state.Target.localRotation = state.AppliedRotation;
                bool hidden = state.BlinkPhase % 2 == 0;
                for (int i = 0; i < state.Renderers.Length; i++)
                {
                    if (!state.Renderers[i]) continue;
                    state.Colors[i] = state.Renderers[i].color;
                    state.HiddenStates[i] = state.Renderers[i].forceRenderingOff;
                    var color = state.Colors[i];
                    if (hidden) color.a = 0;
                    state.AppliedColors[i] = color;
                    state.Renderers[i].color = color;
                    state.AppliedHiddenStates[i] = hidden || state.HiddenStates[i];
                    state.Renderers[i].forceRenderingOff = state.AppliedHiddenStates[i];
                }
                state.Applied = true;
            }
            foreach (var target in _hitFinished) _hits.Remove(target);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                ResetPixel();
                DisposeScreenEffects();
                instance = null;
            }
        }
    }
}




