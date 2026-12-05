using System;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MessageSendingOption : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField ]private EventChannelSO eventChannel;
        private MessageSO _myData;
        private bool _canUse;
        public void Initialize(MessageSO data)
        {
            _canUse = true;
            _myData = data;
            text.text = _myData.Text;
            eventChannel.AddListener<MessageChoosesData>(Choosed);
        }
        public void Choose()
        {
            if (!_canUse) return;
            eventChannel.RaiseEvent(new MessageChoosesData(_myData));
        }

        private void Choosed(MessageChoosesData data)
        {
            eventChannel.RemoveListener<MessageChoosesData>(Choosed);
            text.SetText(string.Empty);
            _canUse = false;
        }
    }
}