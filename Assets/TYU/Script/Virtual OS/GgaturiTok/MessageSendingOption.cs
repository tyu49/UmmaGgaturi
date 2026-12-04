using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MessageSendingOption : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        private MessageSO _myData;
        private bool _canUse;
        public void Initialize(MessageSO data)
        {
            _canUse = true;
            _myData = data;
            text.text = _myData.Text;
            EventBus<MessageChoosesData>.Subscribe(Choosed);
        }
        public void Choose()
        {
            if (!_canUse) return;
            EventBus<MessageChoosesData>.Publish(new MessageChoosesData()
            {
                data = _myData
            });
            EventBus<MessageChoosesData>.Publish(new MessageChoosesData());
        }

        private void Choosed(MessageChoosesData data)
        {
            EventBus<MessageChoosesData>.Unsubscribe(Choosed);
            text.SetText(string.Empty);
            _canUse = false;
        }
    }
}