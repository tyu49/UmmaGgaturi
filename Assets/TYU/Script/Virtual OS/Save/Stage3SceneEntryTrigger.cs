using System.Collections;
using TYU.Script.Virtual_OS.GgaturiTok;
using TYU.Script.Virtual_OS.GgaturiTok.Stage4;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 마지막 스테이지(GameScene2 / Stage3Scene) 진입 시 ILOVEYOU 메시지 시퀀스를 시작합니다.
    /// openChatOnStart가 켜져 있으면 씬 시작 직후 까투리톡 창을 열어 즉시 메시지 수신을 시작합니다.
    /// </summary>
    public sealed class Stage3SceneEntryTrigger : MonoBehaviour
    {
        [SerializeField] private bool openChatOnStart = true;

        private bool _triggered;

        private IEnumerator Start()
        {
            if (_triggered)
                yield break;

            _triggered = true;
            EventBus<Stage3ModelTransferCompleted>.Publish(new Stage3ModelTransferCompleted());

            if (!openChatOnStart)
                yield break;

            // ApplicationManager 및 창 초기화가 끝난 직후 까투리톡 창을 엽니다.
            yield return null;

            var mainChat = FindAnyObjectByType<MainGgaturi>(FindObjectsInactive.Include);
            if (mainChat == null)
                yield break;

            var sequence = mainChat.GetComponentInChildren<ForthStageSequence>(true);
            mainChat.OpenWindow();
            mainChat.BringToFront();
            sequence?.ShowIncomingMessages();
        }
    }
}
