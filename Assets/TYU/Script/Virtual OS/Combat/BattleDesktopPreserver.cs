using UnityEngine;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 1·2스테이지 전투(MemezGameBattle, BonziGameBattle) 중 Virtaul OS의 CanvasGroup이 투명화되더라도
    /// 바탕화면 배경(Application/BackGround)과 하단 작업표시줄(TaskBarCvs)은 계속 표시하고,
    /// 전투 중 오클릭만 차단한 뒤 종료 시 복원합니다.
    /// </summary>
    public sealed class BattleDesktopPreserver : MonoBehaviour
    {
        [SerializeField] private CanvasGroup desktopGroup;
        [SerializeField] private GameObject taskBarRoot;
        [SerializeField] private GameObject wallpaperRoot;

        private CanvasGroup _taskBarGroup;
        private CanvasGroup _wallpaperGroup;
        private bool _wasBattleHidden;

        private void Awake()
        {
            EnsurePreservedGroups();
        }

        private void LateUpdate()
        {
            if (desktopGroup == null || taskBarRoot == null)
                return;

            EnsurePreservedGroups();
            if (_taskBarGroup == null)
                return;

            bool battleHidden = desktopGroup.alpha < 0.5f;
            if (battleHidden == _wasBattleHidden)
                return;

            _wasBattleHidden = battleHidden;
            ApplyGroupState(_taskBarGroup, battleHidden);
            ApplyGroupState(_wallpaperGroup, battleHidden);
        }

        private static void ApplyGroupState(CanvasGroup group, bool battleHidden)
        {
            if (group == null)
                return;

            group.ignoreParentGroups = true;
            group.alpha = 1f;
            group.interactable = !battleHidden;
            group.blocksRaycasts = !battleHidden;
        }

        private void EnsurePreservedGroups()
        {
            EnsureTaskBarGroup();
            EnsureWallpaperGroup();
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

        private void EnsureWallpaperGroup()
        {
            if (_wallpaperGroup != null)
                return;

            if (wallpaperRoot == null && desktopGroup != null)
            {
                var found = desktopGroup.transform.Find("Application/BackGround");
                if (found != null)
                    wallpaperRoot = found.gameObject;
            }

            if (wallpaperRoot == null)
                return;

            if (!wallpaperRoot.TryGetComponent(out _wallpaperGroup))
                _wallpaperGroup = wallpaperRoot.AddComponent<CanvasGroup>();

            _wallpaperGroup.ignoreParentGroups = true;
            _wallpaperGroup.alpha = 1f;

            var lp = wallpaperRoot.transform.localPosition;
            if (Mathf.Abs(lp.z) > 0.01f)
                wallpaperRoot.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        }
    }
}
