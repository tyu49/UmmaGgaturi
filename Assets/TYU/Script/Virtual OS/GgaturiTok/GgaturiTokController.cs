using System;
using System.Collections.Generic;
using System.Linq;
using SUNFISHH.Scripts;
using TYU.Script;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.GgaturiTok;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.UI;

public class GgaturiTokController : AbstractWindow
{
    [SerializeField] private Transform areaTrm;
    [SerializeField] private MessageSender sender;
    [SerializeField] private MessageSO firstMessage;
    [SerializeField ]private EventChannelSO eventChannel;
    [SerializeField] private bool isMain;
    private List<TokMessage> _messagesList = new();
    private float _defaultHeight;
    private RectTransform _areaRtTrm;
    internal bool SuppressReceiveSound { get; private set; }
    protected override bool CanDrag => isMain;

    protected override void Setting()
    {
        base.Setting();
    }

    protected virtual void OnDestroy()
    {
        eventChannel.RemoveListener<MessageChoosesData>(GetSenderMessage);
        
    }

    private void Start()
    {
        try
        {
            SuppressReceiveSound = true;
            PushNewMessage(firstMessage);
        }
        finally
        {
            SuppressReceiveSound = false;
        }
        eventChannel.AddListener<MessageChoosesData>(GetSenderMessage);
    }
    public void PushNewMessage(MessageSO data)
    {
        Debug.Log(data);
        var nwMsg = AppendMessage(data);
        if (data.HasReplyOption)
        {
            sender.GiveData(data.ReplyOption);
        }
        else
        {
            nwMsg.MakeNewEvent();
        }
    }
    internal TokMessage AppendMessage(MessageSO data)
    {
        var message = Instantiate(data.MyMessage, areaTrm);
        message.Initialize(data, this);
        _messagesList.Add(message);
        return message;
    }

    private void GetSenderMessage(MessageChoosesData data) => PushNewMessage(data.Data);

    public void ResetToInitialMessage()
    {
        for (int i = _messagesList.Count - 1; i >= 0; i--)
        {
            if (_messagesList[i] != null)
                Destroy(_messagesList[i].gameObject);
        }
        _messagesList.Clear();

        if (sender != null)
            sender.ClearOptions();

        if (firstMessage != null)
        {
            try
            {
                SuppressReceiveSound = true;
                PushNewMessage(firstMessage);
            }
            finally
            {
                SuppressReceiveSound = false;
            }
        }
    }
}
