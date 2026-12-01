using UnityEngine;
using UnityEngine.InputSystem;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public class PlayerGuardVisual : MonoBehaviour
    {
        [SerializeField] private ParticleSystem parryEffect;
        [SerializeField] private GameObject guardSprite;

        [SerializeField] private float parryDuration = 0.15f;

        [SerializeField] private Vector2 shakeAmplitude = new Vector2(0.03f, 0.03f);
        [SerializeField] private float shakeFrequency = 30f;
        [SerializeField] private float rotationAmplitude = 2f;

        private Transform _guardTrm;
        private Vector3 _originPosition;
        private Quaternion _originRotation;

        private float _guardStartTime;
        private float _noiseSeed;

        public bool IsGuarding { get; private set; }

        public bool IsParrying => IsGuarding && Time.time - _guardStartTime < parryDuration;

        private void Awake()
        {
            _guardTrm = guardSprite.transform;

            _originPosition = _guardTrm.localPosition;
            _originRotation = _guardTrm.localRotation;

            _noiseSeed = Random.Range(0f, 1000f);

            guardSprite.SetActive(false);
        }

        private void Update()
        {
            if (Mouse.current == null)
            {
                if (IsGuarding)
                    EndGuard();

                return;
            }

            if (Mouse.current.rightButton.wasPressedThisFrame)
                StartGuard();

            if (!Mouse.current.rightButton.isPressed && IsGuarding)
                EndGuard();
        }

        private void LateUpdate()
        {
            if (IsGuarding)
                ShakeGuard();
        }

        public void StartGuard()
        {
            if (IsGuarding) return;

            IsGuarding = true;
            _guardStartTime = Time.time;

            guardSprite.SetActive(true);

            if (parryEffect != null)
            {
                parryEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                parryEffect.Play(true);
            }
        }

        public void EndGuard()
        {
            IsGuarding = false;

            _guardTrm.localPosition = _originPosition;
            _guardTrm.localRotation = _originRotation;

            guardSprite.SetActive(false);
        }

        private void ShakeGuard()
        {
            float time = (Time.time - _guardStartTime) * shakeFrequency;

            float noiseX = GetNoise(time, _noiseSeed);
            float noiseY = GetNoise(time, _noiseSeed + 100f);
            float noiseRotation = GetNoise(time, _noiseSeed + 200f);

            Vector3 offset = new Vector3(
                noiseX * shakeAmplitude.x,
                noiseY * shakeAmplitude.y,
                0f
            );

            _guardTrm.localPosition = _originPosition + offset;

            _guardTrm.localRotation = _originRotation *
                                      Quaternion.Euler(0f, 0f, noiseRotation * rotationAmplitude);
        }

        private float GetNoise(float time, float seed)
        {
            return Mathf.Clamp01(Mathf.PerlinNoise(time, seed)) * 2f - 1f;
        }

        private void OnDisable()
        {
            if (IsGuarding)
                EndGuard();
        }
    }
}