using System;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class TokMessage : MonoBehaviour
    {
        [SerializeField] protected TextMeshProUGUI text;
        protected GgaturiTokController Controller;
        protected MessageSO MyData;
        public virtual void Initialize(MessageSO data, GgaturiTokController controller)
        {
            MyData = data;
            Controller = controller;
            text.SetText(data.Text);
        }
        public virtual void MakeNewEvent()
        {
            if (MyData.IsEndMessage)
            {
                IndividualEventBus<GgaturiTokEvent>.Publish(MyData.MyEvent);
                return;
            }
            Controller.PushNewMessage(MyData.NextMessage);
        }
    }
}