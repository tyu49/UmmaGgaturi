using UnityEngine;
using UnityEngine.InputSystem;

namespace SUNFISHH.Scripts.Player
{
    [RequireComponent(typeof(PlayerAgent))]
    public class WindowCursor : MonoBehaviour
    {
        [SerializeField] private float margin = 8f;

        private PlayerAgent _player;

        private void Awake()
        {
            _player = GetComponent<PlayerAgent>();
        }

        private void Update()
        {
            if (_player.InputLocked || Mouse.current == null) return;

            if (_player.IsDead || _player.CurRange == null)
            {
                Cursor.visible = true;
                return;
            }

            Rect rect = AbstractAgent.GetWorldRect(_player.CurRange);
            rect.min -= Vector2.one * margin;
            rect.max += Vector2.one * margin;
            Cursor.visible = !rect.Contains(Mouse.current.position.ReadValue());
        }

        private void OnDisable()
        {
            Cursor.visible = true;
        }
    }
}
