using System;
using System.Collections.Generic;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MessageSender : MonoBehaviour
    {
        [SerializeField] private EventChannelSO eventChannel;
        [SerializeField] private List<MessageSendingOption> options;
        private MessageChoiceSO _currentData;

        private void Start()
        {
            eventChannel.AddListener<MessageChoosesData>(ChooseOption);
        }

        private void OnDestroy()
        {
            eventChannel.RemoveListener<MessageChoosesData>(ChooseOption);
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

        public void ClearOptions()
        {
            _currentData = null;
            foreach (var item in options)
            {
                if (item != null)
                {
                    item.ResetOption();
                    item.gameObject.SetActive(false);
                }
            }
        }
    }

    public class MessageChoosesData : GameEvent
    {
        public MessageChoosesData(MessageSO data)
        {
            Data = data;
        }

        public MessageSO Data { get; private set; }
    }

}