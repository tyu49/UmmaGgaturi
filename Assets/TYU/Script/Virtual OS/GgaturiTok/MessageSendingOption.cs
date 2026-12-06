using System;
using SUNFISHH.Scripts.Sound;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MessageSendingOption : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private EventChannelSO eventChannel;
        private Button _button;
        private MessageSO _myData;
        private bool _canUse;

        public bool CanUse => _canUse;

        private void Awake()
        {
            TryGetComponent(out _button);
            SyncButtonInteractable();
        }

        public void Initialize(MessageSO data)
        {
            _canUse = true;
            _myData = data;
            text.text = _myData.Text;
            SyncButtonInteractable();
            eventChannel.AddListener<MessageChoosesData>(Choosed);
        }

        public void Choose()
        {
            if (!_canUse) return;
            SoundManager.Play(SoundType.ChatSend);
            eventChannel.RaiseEvent(new MessageChoosesData(_myData));
        }

        public void ResetOption()
        {
            if (eventChannel != null)
                eventChannel.RemoveListener<MessageChoosesData>(Choosed);
            if (text != null)
                text.SetText(string.Empty);
            _myData = null;
            _canUse = false;
            SyncButtonInteractable();
        }

        private void Choosed(MessageChoosesData data)
        {
            eventChannel.RemoveListener<MessageChoosesData>(Choosed);
            text.SetText(string.Empty);
            _canUse = false;
            SyncButtonInteractable();
        }

        private void SyncButtonInteractable()
        {
            if (_button == null)
                TryGetComponent(out _button);
            if (_button != null)
                _button.interactable = _canUse;
        }
    }
}