using System;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 2 고양이: UI 좌표로 직선 이동, FX 카메라 공간에 그림. 접촉 피해 1회 (무지개는 판정 없음)
    public class NyanCatRunner : MonoBehaviour
    {
        private TrailRenderer[] _trails;
        private PlayerAgent _player;
        private Action<NyanCatRunner> _onFinish;
        private Vector2 _uiPos;
        private float _endX;
        private float _speed;
        private int _damage;
        private float _hitRadius;
        private bool _hit;
        private bool _running;

        private void Awake()
        {
            _trails = GetComponentsInChildren<TrailRenderer>(true);
        }

        public void Run(Vector2 startUiPos, float endX, float speed, PlayerAgent player, int damage, float hitRadius,
            float scale, Action<NyanCatRunner> onFinish)
        {
            _uiPos = startUiPos;
            _endX = endX;
            _speed = speed;
            _player = player;
            _damage = damage;
            _hitRadius = hitRadius;
            _onFinish = onFinish;
            _hit = false;
            _running = true;

            transform.localScale = Vector3.one * scale;
            transform.position = UIEffectCamera.ToFx(_uiPos);
            foreach (var trail in _trails)
            {
                trail.transform.position = transform.position;
                trail.Clear();
            }
        }

        private void Update()
        {
            if (!_running) return;

            _uiPos.x += _speed * Time.deltaTime;
            transform.position = UIEffectCamera.ToFx(_uiPos);

            if (!_hit && _player != null && !_player.IsDead
                && ((Vector2)_player.transform.position - _uiPos).sqrMagnitude <= _hitRadius * _hitRadius)
            {
                _hit = true;
                _player.TakeDamage(_damage, _uiPos - Vector2.right);
            }

            if (_uiPos.x >= _endX) Finish();
        }

        public void Finish()
        {
            if (!_running) return;
            _running = false;
            _onFinish?.Invoke(this);
        }
    }
}
