using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class MainGgaturi : GgaturiTokController
    {
        [SerializeField ]private GameObject chat;
        [SerializeField] private MessageSO data;
        protected override void Awake()
        {
            base.Awake();
            EventBus<CombatEndEvent>.Subscribe(MakeSecondStageMessages);
        }

        [ContextMenu("Init")]
        private void Testd() => MakeSecondStageMessages(new CombatEndEvent(1, true));
        private void MakeSecondStageMessages(CombatEndEvent dd)
        {
            if (!dd.IsClear || dd.Stage != 1) return;
            EventBus<CombatEndEvent>.Unsubscribe(MakeSecondStageMessages);
            chat.SetActive(true);
            PushNewMessage(data);
        }
    }
}