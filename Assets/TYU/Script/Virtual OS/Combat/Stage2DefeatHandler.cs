using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Player;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.GgaturiTok;
using TYU.Script.Virtual_OS.Mail;
using TYU.Script.Virtual_OS.Virus;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 2스테이지(BonziBuddy) 전투 패배 시 1스테이지 클리어 직후 상태로 복원하는 핸들러입니다.
    /// </summary>
    public sealed class Stage2DefeatHandler : MonoBehaviour, IStageDefeatHandler
    {
        [SerializeField] private BonziBuddySequence bonziSequence;
        [SerializeField] private BonziBuddyBattleTransition bonziTransition;
        [SerializeField] private ViewerSequence viewerSequence;
        [SerializeField] private MainGgaturi mainGgaturi;
        [SerializeField] private GameObject activeStage2BattleRoot;

        public int StageNumber => 2;
        public bool CanHandleDefeat => isActiveAndEnabled;

        public void SetActiveBattleRoot(GameObject battleRoot) => activeStage2BattleRoot = battleRoot;

        private void OnEnable() => CombatDefeatCoordinator.Register(this);

        private void OnDisable() => CombatDefeatCoordinator.Unregister(this);

        public void OnDefeatStarted()
        {
            var player = FindAnyObjectByType<PlayerAgent>();
            if (player != null)
                player.InputLocked = true;
        }

        public void RestorePreBattleState()
        {
            if (activeStage2BattleRoot != null)
            {
                activeStage2BattleRoot.SetActive(false);
                Destroy(activeStage2BattleRoot);
                activeStage2BattleRoot = null;
            }

            if (bonziTransition == null)
                bonziTransition = FindAnyObjectByType<BonziBuddyBattleTransition>(FindObjectsInactive.Include);
            bonziTransition?.ResetTransition();

            if (bonziSequence == null)
                bonziSequence = FindAnyObjectByType<BonziBuddySequence>(FindObjectsInactive.Include);
            bonziSequence?.ResetToPreSequence();

            if (viewerSequence == null)
                viewerSequence = FindAnyObjectByType<ViewerSequence>(FindObjectsInactive.Include);
            viewerSequence?.ResetSequence();

            VirusManager.Instance?.ResetVirusDanger(VirusEnum.BonziBuddy);

            // 1스테이지 클리어 직후 이후에 새로 설치된 앱을 모두 제거합니다.
            ApplicationManager.Instance?.RestoreAppsToCheckpoint(1);

            // 1스테이지 클리어 직후 상태 유지: 까투리톡(2스테이지 메시지 상태)은 보존하고 나머지 열린 창만 정리합니다.
            if (mainGgaturi == null)
                mainGgaturi = FindAnyObjectByType<MainGgaturi>(FindObjectsInactive.Include);

            var windowCanvas = ApplicationManager.Instance != null ? ApplicationManager.Instance.WindowCanvas : null;
            if (windowCanvas != null)
            {
                foreach (var window in windowCanvas.GetComponentsInChildren<AbstractWindow>(true))
                {
                    if (window == null || window == mainGgaturi)
                        continue;
                    if (mainGgaturi != null && window.transform.IsChildOf(mainGgaturi.transform))
                        continue;
                    if (window.IsOpen)
                        window.CloseWindow();
                }
            }

            Cursor.visible = true;
        }
    }
}
