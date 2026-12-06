using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SUNFISHH.Scripts.UI
{
    // TaskbarDesktopMenus의 ESC 닫기 이후에 실행
    [DefaultExecutionOrder(100)]
    public class SettingsMenu : MonoBehaviour
    {
        [SerializeField] private TaskbarDesktopMenus menus;

        private UpgradeSelectUI _upgradeUI;
        private PlayerAgent _player;
        private bool _wasOpen;
        private bool _isLocked;
        private bool _prevPaused;
        private bool _prevCursor;
        private bool _prevInput;

        public bool IsOpen => _isLocked;

        private void Start()
        {
            if (menus == null) menus = FindAnyObjectByType<TaskbarDesktopMenus>();
            _upgradeUI = FindAnyObjectByType<UpgradeSelectUI>();
        }

        private void Update()
        {
            if (menus == null) return;

            bool upgradeOpen = _upgradeUI != null && _upgradeUI.IsOpen;
            if (!upgradeOpen && !_wasOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                menus.ToggleVolumeWindow();

            _wasOpen = IsMenuOpen();
            bool lockNeeded = _wasOpen && !upgradeOpen;
            if (lockNeeded != _isLocked) Lock(lockNeeded);
        }

        public void Open()
        {
            if (menus != null && !IsMenuOpen()) menus.ToggleVolumeWindow();
        }

        public void Close()
        {
            if (menus != null) menus.CloseMenus();
        }

        private bool IsMenuOpen() => menus.startMenu.activeSelf || menus.volumeWindow.activeSelf;

        private void Lock(bool locked)
        {
            _isLocked = locked;
            if (locked)
            {
                if (_player == null) _player = FindAnyObjectByType<PlayerAgent>();
                _prevPaused = TimeController.IsPaused;
                _prevCursor = Cursor.visible;
                _prevInput = _player != null && _player.InputLocked;

                TimeController.SetPaused(true);
                Cursor.visible = true;
                if (_player != null) _player.InputLocked = true;
                return;
            }

            TimeController.SetPaused(_prevPaused);
            Cursor.visible = _prevCursor;
            if (_player != null) _player.InputLocked = _prevInput;
        }

        private void OnDisable()
        {
            if (_isLocked) Lock(false);
        }
    }
}
