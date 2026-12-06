using PrimeTween;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    [DefaultExecutionOrder(-10)]
    public class MainGgaturi : GgaturiTokController
    {
        [SerializeField ]private GameObject chat;
        [SerializeField] private MessageSO data;
        [SerializeField] private CanvasGroup titleBarControls;
        [SerializeField] private BoxCollider2D battleRange;

        private bool _battleWindowLocked;
        private bool _restoreWindowedMode;
        private bool _titleBarWasInteractable;
        private bool _layerReplaceWasEnabled;
        private RectTransform _battleArea;

        protected override bool CanDrag => !_battleWindowLocked && base.CanDrag;
        internal BoxCollider2D BattleRange => battleRange;

        protected override void Awake()
        {
            base.Awake();
            EventBus<CombatEndEvent>.Subscribe(MakeSecondStageMessages);
        }

        protected override void OnDestroy()
        {
            EventBus<CombatEndEvent>.Unsubscribe(MakeSecondStageMessages);
            base.OnDestroy();
        }

        internal void LockBattleWindow(RectTransform battleArea)
        {
            if (_battleWindowLocked)
                return;

            _battleWindowLocked = true;
            _battleArea = battleArea;
            _restoreWindowedMode = !IsMax;
            if (titleBarControls != null)
            {
                _titleBarWasInteractable = titleBarControls.interactable;
                titleBarControls.interactable = false;
            }

            if (_restoreWindowedMode)
                base.MaxWindow();

            BringToFront();

            if (TryGetComponent<WindowLayerReplace>(out var layerReplace))
            {
                _layerReplaceWasEnabled = layerReplace.enabled;
                layerReplace.enabled = false;
            }

            NormalizeLocalZ();
            SyncBattleRange();
        }

        internal void SyncBattleRange()
        {
            if (_battleArea == null || battleRange == null)
                return;

            Canvas.ForceUpdateCanvases();
            var boxTransform = battleRange.transform;
            var rect = _battleArea.rect;
            Vector2 min = boxTransform.InverseTransformPoint(_battleArea.TransformPoint(rect.min));
            Vector2 max = boxTransform.InverseTransformPoint(_battleArea.TransformPoint(rect.max));
            battleRange.size = max - min;
            battleRange.offset = (min + max) * 0.5f;
            battleRange.enabled = true;
            Physics2D.SyncTransforms();
        }

        internal void UnlockBattleWindow()
        {
            if (!_battleWindowLocked)
                return;

            _battleWindowLocked = false;
            _battleArea = null;
            if (battleRange != null)
                battleRange.enabled = false;

            if (TryGetComponent<WindowLayerReplace>(out var layerReplace))
                layerReplace.enabled = _layerReplaceWasEnabled;

            if (_restoreWindowedMode && IsMax && isActiveAndEnabled)
                base.MaxWindow();

            if (titleBarControls != null)
                titleBarControls.interactable = _titleBarWasInteractable;
        }

        public override void OnWindowUpdate()
        {
            if (_battleArea == null || battleRange == null)
                return;

            var window = (RectTransform)transform;
            if (window.anchorMin != Vector2.zero || window.anchorMax != Vector2.one || window.sizeDelta != Vector2.zero)
                return;

            // AbstractWindow expands its Range to the whole window before calling this hook.
            var boxTransform = battleRange.transform;
            var rect = _battleArea.rect;
            Vector2 min = boxTransform.InverseTransformPoint(_battleArea.TransformPoint(rect.min));
            Vector2 max = boxTransform.InverseTransformPoint(_battleArea.TransformPoint(rect.max));
            battleRange.size = max - min;
            battleRange.offset = (min + max) * 0.5f;
            battleRange.enabled = true;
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

        public override void OpenWindow()
        {
            Tween.StopAll(transform);
            base.OpenWindow();
            NormalizeLocalZ();
        }

        public override void CloseWindow()
        {
            if (!_battleWindowLocked)
            {
                base.CloseWindow();
                NormalizeLocalZ();
            }
        }

        internal void NormalizeLocalZ()
        {
            var lp = transform.localPosition;
            if (Mathf.Abs(lp.z) > 0.01f)
                transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        }

        [ContextMenu("Init")]
        private void Testd() => MakeSecondStageMessages(new CombatEndEvent(1, true));
        private void MakeSecondStageMessages(CombatEndEvent dd)
        {
            if (!dd.IsClear || dd.Stage != 1) return;
            EventBus<CombatEndEvent>.Unsubscribe(MakeSecondStageMessages);
            chat.SetActive(true);
            SoundManager.Play(SoundType.ChatReceive);
            PushNewMessage(data);
        }
        
    }
    
}
