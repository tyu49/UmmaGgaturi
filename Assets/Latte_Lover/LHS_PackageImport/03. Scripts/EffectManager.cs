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
        
        [SerializeField] private Material PixelizeMat;
        private Tween _pixelTween;
        private int CurrentPixelCount;
        
        private static readonly int _PixelCount = Shader.PropertyToID("_PixelCount"); //만지지마!!!!!!!!!!!!!!!!

        public void SetPixel(int value)
        {
            if(_pixelTween.isAlive)
                _pixelTween.Stop();
            CurrentPixelCount = value;
            if (PixelizeMat) PixelizeMat.SetInt(_PixelCount,CurrentPixelCount);
        }

        public void ResetPixel()
        {
            if(_pixelTween.isAlive)
                _pixelTween.Stop();
            CurrentPixelCount = 3840;
            if (PixelizeMat) PixelizeMat.SetInt(_PixelCount, CurrentPixelCount);
        }
        
        public void PixelLerp(int EndPixel,float duration)
        {
            CurrentPixelCount = EndPixel;
            PixelFade(CurrentPixelCount,duration);
        }
        private void PixelFade(int target, float duration)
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


        #region Jansang

//지정 시간만큼 잔상 나옴
        public void PlayAfterImage(SpriteRenderer target, float interval, float duration,float afterImageLifetime, Color color, float alpha)
        {
            if (target == null || interval <= 0f || duration <= 0f || afterImageLifetime <= 0f) return;

            StartCoroutine(AfterImageRoutine(target, interval, duration, color, alpha, afterImageLifetime));
        }

        private IEnumerator AfterImageRoutine(SpriteRenderer target, float interval, float duration, Color color,
            float alpha, float afterImageLifetime)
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

        private void CreateAfterImage(SpriteRenderer target, Color color, float alpha, float fadeDuration)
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

        private IEnumerator FadeAfterImage(SpriteRenderer renderer, float duration)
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

        public void StartAfterImage(SpriteRenderer target, float interval, float afterImageLifetime, Color color, float alpha)
        {
            if (target == null || interval <= 0f || afterImageLifetime <= 0f) return;
            if (_afterImageCoroutines.ContainsKey(target)) return;

            Coroutine coroutine =
                StartCoroutine(ToggleAfterImageRoutine(target, interval, color, alpha, afterImageLifetime));

            _afterImageCoroutines.Add(target, coroutine);
        }

        public void StopAfterImage(SpriteRenderer target)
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
            float flashDuration, FlashMode flashMode)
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


        #region Parameter driven screen inversion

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

        public void PlayScreenInvert(float fadeInSeconds, float holdSeconds, float fadeOutSeconds, float strength, bool useUnscaledTime)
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

        /// <summary>진행 중인 효과를 현재 강도에서 부드럽게 종료합니다.</summary>
        public void StopScreenInvert(float fadeOutSeconds)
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

        // Useful for a timeline, cutscene or a manually controlled transition.
        public void SetScreenInvertAmount(float amount)
        {
            if (!EnsureScreenInvertOverlay()) return;
            _invertPlaying = false;
            ApplyScreenInvertAmount(Mathf.Clamp01(amount));
        }

        private void Update()
        {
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

        private void OnDisable() { ResetScreenInvert(); }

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




