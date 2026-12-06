using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MainGgaturi : GgaturiTokController
    {
        [SerializeField ]private GameObject chat;
        [SerializeField] private MessageSO data;
        [SerializeField] private CanvasGroup titleBarControls;

        private bool _battleWindowLocked;
        private bool _restoreWindowedMode;
        private bool _titleBarWasInteractable;

        protected override bool CanDrag => !_battleWindowLocked && base.CanDrag;

        protected override void Awake()
        {
            base.Awake();
            EventBus<CombatEndEvent>.Subscribe(MakeSecondStageMessages);
        }

        internal void LockBattleWindow()
        {
            if (_battleWindowLocked)
                return;

            _battleWindowLocked = true;
            _restoreWindowedMode = !IsMax;
            if (titleBarControls != null)
            {
                _titleBarWasInteractable = titleBarControls.interactable;
                titleBarControls.interactable = false;
            }

            if (_restoreWindowedMode)
                base.MaxWindow();

            BringToFront();
        }

        internal void UnlockBattleWindow()
        {
            if (!_battleWindowLocked)
                return;

            _battleWindowLocked = false;
            if (_restoreWindowedMode && IsMax)
                base.MaxWindow();

            if (titleBarControls != null)
                titleBarControls.interactable = _titleBarWasInteractable;
        }

        public override void MinWindow()
        {
            if (!_battleWindowLocked)
                base.MinWindow();
        }

        public override void MaxWindow()
        {
            if (!_battleWindowLocked)
                base.MaxWindow();
        }

        public override void CloseWindow()
        {
            if (!_battleWindowLocked)
                base.CloseWindow();
        }

        [ContextMenu("Init")]
        private void Testd() => MakeSecondStageMessages(new CombatEndEvent(1, true));
        private void MakeSecondStageMessages(CombatEndEvent dd)
        {
            if (!dd.IsClear || dd.Stage != 1) return;
            EventBus<CombatEndEvent>.Unsubscribe(MakeSecondStageMessages);
            chat.SetActive(true);
            PushNewMessage(data);
        }
        
    }
    
}
