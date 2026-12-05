using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Player.Weapon
{
    // Overlay 캔버스는 파티클이 안 보여서 RenderTexture에 직접 그림 : AI 활용
    public class WeaponEffect : MonoBehaviour
    {
        private const int TEXTURE_SIZE = 512;
        private static readonly Vector3 STAGE_POS = new(10000f, 10000f, 0f);

        private RawImage _image;
        private RenderTexture _texture;
        private Material _material;
        private Mesh[] _meshes;
        private CommandBuffer _buffer;
        private float _viewSize;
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
            _texture = new RenderTexture(TEXTURE_SIZE, TEXTURE_SIZE, 16, RenderTextureFormat.ARGBHalf);

            _image = GetComponent<RawImage>();
            _image.texture = _texture;
            _image.raycastTarget = false;
            _material = new Material(shader);
            _image.material = _material;

            _effect = Instantiate(prefab, STAGE_POS, prefab.transform.rotation);
            foreach (var particle in _effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                // 머티리얼 없는 루트 제외
                if (particle.GetComponent<ParticleSystemRenderer>().sharedMaterial != null)
                    _particles.Add(particle);
            }

            _viewSize = viewSize;
            _buffer = new CommandBuffer();
            _meshes = new Mesh[_particles.Count];
            for (int i = 0; i < _meshes.Length; i++) _meshes[i] = new Mesh();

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

        private void LateUpdate()
        {
            if (!_image.enabled) return;

            float half = _viewSize * 0.5f;
            var view = Matrix4x4.TRS(STAGE_POS + Vector3.back * 10f, Quaternion.identity, new Vector3(1f, 1f, -1f)).inverse;

            _buffer.Clear();
            _buffer.SetRenderTarget(_texture);
            _buffer.ClearRenderTarget(true, true, Color.clear);
            _buffer.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-half, half, -half, half, 0.1f, 100f));

            for (int i = 0; i < _particles.Count; i++)
            {
                if (_particles[i].particleCount == 0) continue;
                var particleRenderer = _particles[i].GetComponent<ParticleSystemRenderer>();
                particleRenderer.BakeMesh(_meshes[i], Camera.main,
                    ParticleSystemBakeMeshOptions.BakePosition | ParticleSystemBakeMeshOptions.BakeRotationAndScale);
                _buffer.DrawMesh(_meshes[i], Matrix4x4.identity, particleRenderer.sharedMaterial, 0, 0);
            }

            Graphics.ExecuteCommandBuffer(_buffer);
        }

        private void SetVisible(bool value)
        {
            if (_image != null) _image.enabled = value;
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
            if (_texture != null) Destroy(_texture);
            if (_material != null) Destroy(_material);
            _buffer?.Release();
            if (_meshes == null) return;
            foreach (var mesh in _meshes) Destroy(mesh);
        }
    }
}
