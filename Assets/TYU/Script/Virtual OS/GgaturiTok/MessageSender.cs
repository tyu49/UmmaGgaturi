using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MessageSender : MonoBehaviour
    {
        [SerializeField] private List<MessageSendingOption> options;
        private MessageChoiceSO _currentData;

        private void Start()
        {
            EventBus<MessageChoosesData>.Subscribe(ChooseOption);
        }

        private void OnDestroy()
        {
            EventBus<MessageChoosesData>.Unsubscribe(ChooseOption);
        }

        public void GiveData(MessageChoiceSO option)
        {//선택지들 주기
            _currentData = option;
            int index = 0;
            foreach (var item in options)
                item.gameObject.SetActive(false);
            foreach (var optionData in _currentData.ReplyOption)
            {
                options[index].gameObject.SetActive(true);
                options[index++].Initialize(optionData);
            }
        }
        private void ChooseOption(MessageChoosesData data)
        {
            _currentData = null;
        }
    }

    public struct MessageChoosesData
    {
        public MessageSO data;
    }

}