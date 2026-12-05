using System;
using System.Collections.Generic;
using System.Linq;
using SUNFISHH.Scripts;
using TYU.Script;
using TYU.Script.Virtual_OS.GgaturiTok;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;
using UnityEngine.UI;

public class GgaturiTokController : AbstractWindow
{
    [SerializeField] private Transform areaTrm;
    [SerializeField] private MessageSender sender;
    [SerializeField] private MessageSO firstMessage;
    
    private List<TokMessage> _messagesList = new();
    private float _defaultHeight;
    private RectTransform _areaRtTrm;
    
    private void Awake()
    {
        base.Awake();
        _areaRtTrm = areaTrm as RectTransform;
        _defaultHeight = _areaRtTrm.sizeDelta.y;
    }

    protected override void Setting()
    {
        base.Setting();
        PushNewMessage(firstMessage);
    }

    private void OnDestroy()
    {
        EventBus<MessageChoosesData>.Unsubscribe(GetSenderMessage);
        
    }

    private void Start()
    {
        // PushNewMessage(firstMessage);
        EventBus<MessageChoosesData>.Subscribe(GetSenderMessage);
    }
    public void PushNewMessage(MessageSO data)
    {
        Debug.Log(data);
        var nwMsg = Instantiate(data.MyMessage, areaTrm);
        nwMsg.Initialize(data, this);
        _messagesList.Add(nwMsg);
        if (data.HasReplyOption)
        {
            sender.GiveData(data.ReplyOption);
        }
        else
        {
            nwMsg.MakeNewEvent();
        }
    }
    [ContextMenu("Tsetsdf")]

    private void GetSenderMessage(MessageChoosesData data) => PushNewMessage(data.data);
}
