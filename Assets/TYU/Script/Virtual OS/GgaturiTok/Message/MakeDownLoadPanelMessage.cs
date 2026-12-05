using System;
using SUNFISHH.Scripts;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MakeDownLoadPanelMessage : TokMessage
    {
        [SerializeField] private AbstractWindow prefab;
        private MakeNewDownLoadPanel _data;
        private void Awake()
        {
            _data = new MakeNewDownLoadPanel(prefab);
        }

        public override void Initialize(MessageSO data, GgaturiTokController controller)
        {
            MyData = data;
            Controller = controller;
        }

        public override void MakeNewEvent()
        {
            base.MakeNewEvent();
        }
        public void MakeDownloadPanel() => EventBus<MakeNewDownLoadPanel>.Publish(_data);
    }
}