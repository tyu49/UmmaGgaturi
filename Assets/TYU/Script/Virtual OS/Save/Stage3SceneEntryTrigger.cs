using TYU.Script.Virtual_OS.GgaturiTok.Stage4;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 3번 씬(마지막 스테이지 진입 직후)에서 최초 까투리톡 창을 열었을 때
    /// ILOVEYOU 메시지가 도착하도록 진입 이벤트를 발행합니다.
    /// ApplicationManager.Awake()가 까투리톡 창을 비활성 상태로 초기화한 뒤 Start()에서 발행하므로,
    /// 창을 열기 전에는 대기하고 최초로 창을 열 때(OnEnable) 메시지가 전송됩니다.
    /// </summary>
    public sealed class Stage3SceneEntryTrigger : MonoBehaviour
    {
        private bool _triggered;

        private void Start()
        {
            if (_triggered)
                return;

            _triggered = true;
            EventBus<Stage3ModelTransferCompleted>.Publish(new Stage3ModelTransferCompleted());
        }
    }
}
