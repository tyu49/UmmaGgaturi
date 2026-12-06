using System.Collections.Generic;
using SUNFISHH.Scripts.Sound;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 6 창 표류: 전투 창들이 화면 안에서 계속 떠다니며 튕김 (한 번 시작하면 보스 처치까지)
    public class WindowDriftPattern : AbstractMemezPattern
    {
        private readonly List<RectTransform> _windows = new();
        private readonly List<Vector2> _velocities = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private readonly Vector3[] _boundsCorners = new Vector3[4];
        private bool _drifting;

        public override float Cooldown => 0f;

        public override bool CanUse() => base.CanUse() && !_drifting;

        protected override void Execute()
        {
            _windows.Clear();
            _velocities.Clear();
            for (int i = 0; i < Runner.Ranges.Count; ++i)
            {
                var range = Runner.Ranges[i];
                if (range == null || range.transform.parent is not RectTransform window) continue;

                float angle = i * Mathf.PI * 0.5f + 0.5f;
                _windows.Add(window);
                _velocities.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Settings.DriftSpeed);
            }
            _drifting = true;
            SoundManager.Play(SoundType.WindowDrift);
        }

        private void Update()
        {
            if (!_drifting) return;

            if (SUNFISHH.Scripts.AbstractWindow.MaxRange != null) return; // 최대화 중엔 멈춤

            for (int i = 0; i < _windows.Count; ++i)
            {
                var window = _windows[i];
                if (window == null || !window.gameObject.activeInHierarchy) continue;

                Vector2 v = _velocities[i];
                window.position += (Vector3)(v * Time.deltaTime);

                window.GetWorldCorners(_corners);
                float minX = 0f;
                float maxX = Screen.width;
                float minY = 0f;
                float maxY = Screen.height;
                if (window.parent is RectTransform parentRect)
                {
                    parentRect.GetWorldCorners(_boundsCorners);
                    minX = _boundsCorners[0].x;
                    maxX = _boundsCorners[2].x;
                    minY = _boundsCorners[0].y;
                    maxY = _boundsCorners[2].y;
                }

                Vector3 push = Vector3.zero;
                if (_corners[0].x < minX) { push.x = minX - _corners[0].x; v.x = Mathf.Abs(v.x); }
                else if (_corners[2].x > maxX) { push.x = maxX - _corners[2].x; v.x = -Mathf.Abs(v.x); }
                if (_corners[0].y < minY) { push.y = minY - _corners[0].y; v.y = Mathf.Abs(v.y); }
                else if (_corners[2].y > maxY) { push.y = maxY - _corners[2].y; v.y = -Mathf.Abs(v.y); }

                window.position += push;
                _velocities[i] = v;
            }
        }

        public override void Stop()
        {
            base.Stop();
            _drifting = false;
        }
    }
}
