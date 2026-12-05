using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    // Overlay 캔버스는 파티클이 안 보여서 RenderTexture로 출력 : AI 활용
    public class WeaponEffect : MonoBehaviour
    {
        private const int TEXTURE_SIZE = 512;
        private static readonly Vector3 STAGE_POS = new(10000f, 10000f, 0f);

        private RawImage _image;
        private RenderTexture _texture;
        private Material _material;
        private Camera _camera;
        private GameObject _effect;
        private readonly List<ParticleSystem> _particles = new();

        public static WeaponEffect Create(GameObject prefab, Shader shader, Transform parent, float viewSize)
        {
            var obj = new GameObject("WeaponEffect", typeof(RectTransform), typeof(RawImage));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);

            var effect = obj.AddComponent<WeaponEffect>();
            effect.Init(prefab, shader, viewSize);
            return effect;
        }

        private void Init(GameObject prefab, Shader shader, float viewSize)
        {
            _texture = new RenderTexture(TEXTURE_SIZE, TEXTURE_SIZE, 16, RenderTextureFormat.ARGB32);

            _image = GetComponent<RawImage>();
            _image.texture = _texture;
            _image.raycastTarget = false;
            _material = new Material(shader);
            _image.material = _material;

            _camera = new GameObject("WeaponEffectCamera").AddComponent<Camera>();
            _camera.transform.position = STAGE_POS + Vector3.back * 10f;
            _camera.orthographic = true;
            _camera.orthographicSize = viewSize * 0.5f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.allowHDR = false;
            _camera.targetTexture = _texture;

            _effect = Instantiate(prefab, STAGE_POS, prefab.transform.rotation);
            foreach (var particle in _effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (particle.GetComponent<ParticleSystemRenderer>().sharedMaterial != null)
                    _particles.Add(particle);
            }

            SetVisible(false);
        }

        public void Play()
        {
            SetVisible(true);
            foreach (var particle in _particles)
            {
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                particle.Play(false);
            }
        }

        private void Update()
        {
            if (!_image.enabled) return;

            foreach (var particle in _particles)
            {
                if (particle.IsAlive(false)) return;
            }

            SetVisible(false);
        }

        private void SetVisible(bool value)
        {
            if (_image != null) _image.enabled = value;
            if (_camera != null) _camera.enabled = value;
        }

        private void OnDisable()
        {
            foreach (var particle in _particles)
            {
                if (particle != null) particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (_effect != null) Destroy(_effect);
            if (_camera != null) Destroy(_camera.gameObject);
            if (_texture != null) Destroy(_texture);
            if (_material != null) Destroy(_material);
        }
    }
}
