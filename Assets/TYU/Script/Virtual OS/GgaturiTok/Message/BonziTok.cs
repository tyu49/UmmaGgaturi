using TYU.Script.Virtual_OS.Mail;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok
{
    public class BonziTok : TokMessage
    {
        public override void MakeNewEvent()
        {
            base.MakeNewEvent();
        }

        public void StartBonzi()
        {
            Debug.Log("StartBonzi");
            EventBus<BonziSeq>.Publish(new BonziSeq());
        }
    }
}