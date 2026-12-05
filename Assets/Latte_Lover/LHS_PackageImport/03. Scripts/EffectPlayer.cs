using System;
using UnityEngine;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public class EffectPlayer : MonoBehaviour
    {
        private ParticleSystem[] _particles;
        private TrailRenderer[] _trails;
        private Action<EffectPlayer> _returnAction;
        private bool _isPlaying;

        public void Initialize(Action<EffectPlayer> returnAction)
        {
            _returnAction = returnAction;
            _particles = GetComponentsInChildren<ParticleSystem>(true);
            _trails = GetComponentsInChildren<TrailRenderer>(true);
            foreach (TrailRenderer trail in _trails)
            {
                trail.autodestruct = false;
                trail.emitting = false;
                trail.Clear();
            }

            foreach (ParticleSystem particle in _particles)
            {
                var main = particle.main;

                main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        public void Play(Vector3 position, Quaternion rotation)
        {
            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = false;
                trail.Clear();
            }
            transform.SetPositionAndRotation(position, rotation);
            gameObject.SetActive(true);
            foreach (TrailRenderer trail in _trails)
            {
                trail.Clear();
                trail.emitting = trail.gameObject.activeInHierarchy;
            }

            foreach (ParticleSystem particle in _particles)
            {
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

                if (particle.gameObject.activeInHierarchy)
                    particle.Play(false);
            }

            _isPlaying = true;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            foreach (ParticleSystem particle in _particles)
            {
                if (particle.IsAlive(false))
                    return;
            }
            foreach (TrailRenderer trail in _trails)
            {
                if (trail.gameObject.activeInHierarchy && trail.positionCount > 1)
                    return;
            }
            

            Release();
        }

        public void Release()
        {
            if (!_isPlaying) return;

            _isPlaying = false;
            _returnAction?.Invoke(this);
        }

        public void ResetEffect()
        {
            _isPlaying = false;
            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = false;
                trail.Clear();
            }

            foreach (ParticleSystem particle in _particles)
            {
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            gameObject.SetActive(false);
        }
    }
}
