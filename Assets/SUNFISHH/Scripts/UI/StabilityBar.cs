using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace SUNFISHH.Scripts.UI
{
    public class StabilityBar : StatusBar
    {
        private PlayerAgent _player;

        protected override float Ratio
        {
            get
            {
                if (_player == null || _player.Stability == null || _player.Stability.MaxStability <= 0) return 0f;
                return Mathf.Clamp01((float)_player.Stability.CurStability / _player.Stability.MaxStability);
            }
        }

        protected override void Start()
        {
            _player = FindAnyObjectByType<PlayerAgent>();
            base.Start();
        }
    }
}
