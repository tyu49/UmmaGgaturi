using UnityEngine;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 1·2스테이지 전투(MemezGameBattle, BonziGameBattle) 중 Virtaul OS의 CanvasGroup이 투명화되더라도
    /// 하단 작업표시줄(TaskBarCvs)은 계속 표시하고, 전투 중 오클릭만 차단한 뒤 종료 시 복원합니다.
    /// </summary>
    public sealed class BattleDesktopPreserver : MonoBehaviour
    {
        [SerializeField] private CanvasGroup desktopGroup;
        [SerializeField] private GameObject taskBarRoot;

        private CanvasGroup _taskBarGroup;
        private bool _wasBattleHidden;

        private void Awake()
        {
            EnsureTaskBarGroup();
        }

        private void LateUpdate()
        {
            if (desktopGroup == null || taskBarRoot == null)
                return;

            EnsureTaskBarGroup();
            if (_taskBarGroup == null)
                return;

            bool battleHidden = desktopGroup.alpha < 0.5f;
            if (battleHidden == _wasBattleHidden)
                return;

            _wasBattleHidden = battleHidden;
            _taskBarGroup.ignoreParentGroups = true;
            _taskBarGroup.alpha = 1f;
            _taskBarGroup.interactable = !battleHidden;
            _taskBarGroup.blocksRaycasts = !battleHidden;
        }

        private void EnsureTaskBarGroup()
        {
            if (taskBarRoot == null || _taskBarGroup != null)
                return;

            if (!taskBarRoot.TryGetComponent(out _taskBarGroup))
                _taskBarGroup = taskBarRoot.AddComponent<CanvasGroup>();

            _taskBarGroup.ignoreParentGroups = true;
            _taskBarGroup.alpha = 1f;

            // Screen Space - Overlay 전환 시 Z 클리핑으로 작업표시줄이 사라지는 것을 방지합니다.
            var rootTransform = taskBarRoot.transform;
            for (int i = 0; i < rootTransform.childCount; i++)
            {
                var child = rootTransform.GetChild(i);
                var lp = child.localPosition;
                if (Mathf.Abs(lp.z) > 0.01f)
                    child.localPosition = new Vector3(lp.x, lp.y, 0f);
            }
        }
    }
}
