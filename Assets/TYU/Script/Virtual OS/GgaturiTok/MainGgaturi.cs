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
        }

        [ContextMenu("Init")]
        private void MakeSecondStageMessages()
        {
            chat.SetActive(true);
            PushNewMessage(data);
        }
        
        
        
    }
}