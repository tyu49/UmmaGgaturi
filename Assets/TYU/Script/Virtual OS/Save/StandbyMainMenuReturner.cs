using SUNFISHH.Scripts.System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 작업표시줄 시작 메뉴의 절전(Standby) 버튼이 눌렸을 때 메인 메뉴 씬으로 복귀합니다.
    /// 외부 TaskbarDesktopMenus 스크립트를 수정하지 않고 onStandby 이벤트에만 연결합니다.
    /// </summary>
    public sealed class StandbyMainMenuReturner : MonoBehaviour
    {
        private const string FallbackMainMenuScene = "MainMenu";

        [SerializeField] private StageSceneCatalogSO sceneCatalog;
        [SerializeField] private TaskbarDesktopMenus taskbarMenus;

        private TaskbarDesktopMenus _subscribedMenus;
        private bool _loading;

        private void OnEnable()
        {
            BindTaskbarMenus();
        }

        private void Start()
        {
            BindTaskbarMenus();
        }

        private void OnDisable()
        {
            UnbindTaskbarMenus();
        }

        private void BindTaskbarMenus()
        {
            if (_subscribedMenus != null)
                return;

            if (taskbarMenus == null)
                taskbarMenus = GetComponentInChildren<TaskbarDesktopMenus>(true);
            if (taskbarMenus == null)
                taskbarMenus = FindAnyObjectByType<TaskbarDesktopMenus>(FindObjectsInactive.Include);

            if (taskbarMenus == null)
                return;

            taskbarMenus.onStandby.AddListener(ReturnToMainMenu);
            _subscribedMenus = taskbarMenus;
        }

        private void UnbindTaskbarMenus()
        {
            if (_subscribedMenus == null)
                return;

            _subscribedMenus.onStandby.RemoveListener(ReturnToMainMenu);
            _subscribedMenus = null;
        }

        public void ReturnToMainMenu()
        {
            if (_loading)
                return;

            string sceneName = sceneCatalog != null && !string.IsNullOrWhiteSpace(sceneCatalog.MainMenuSceneName)
                ? sceneCatalog.MainMenuSceneName
                : FallbackMainMenuScene;

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[StandbyMainMenuReturner] 메인 메뉴 씬 '{sceneName}'이(가) Build Settings에 등록되어 있지 않습니다.", this);
                return;
            }

            _loading = true;
            TimeController.SetPaused(false);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
