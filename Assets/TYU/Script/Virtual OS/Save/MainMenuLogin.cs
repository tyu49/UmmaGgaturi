using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TYU.Script.Virtual_OS.Save
{
    [RequireComponent(typeof(StageSceneLoader))]
    public sealed class MainMenuLogin : MonoBehaviour
    {
        [SerializeField] private GameObject bootPanel;
        [SerializeField] private GameObject loginPanel;
        [SerializeField, Min(0f)] private float loginDelay = 2f;
        [SerializeField] private TMP_InputField username;
        [SerializeField] private TMP_InputField password;
        [SerializeField] private TMP_Text errorMessage;

        private StageSceneLoader _sceneLoader;
        private StageAccountFiles _accounts;
        private bool _loading;

        private void Awake()
        {
            _sceneLoader = GetComponent<StageSceneLoader>();
            _accounts = new StageAccountFiles(UnityEngine.Application.persistentDataPath);
            StageProgressSession.UseGuest();
            bootPanel.SetActive(true);
            loginPanel.SetActive(false);
            errorMessage.text = string.Empty;

            if (username != null) username.onValueChanged.AddListener(ClearErrorMessage);
            if (password != null) password.onValueChanged.AddListener(ClearErrorMessage);
        }

        private void OnDestroy()
        {
            if (username != null) username.onValueChanged.RemoveListener(ClearErrorMessage);
            if (password != null) password.onValueChanged.RemoveListener(ClearErrorMessage);
        }

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(loginDelay);
            loginPanel.SetActive(true);
            if (username != null)
            {
                username.Select();
                username.ActivateInputField();
            }
        }

        private void Update()
        {
            if (_loading || loginPanel == null || !loginPanel.activeInHierarchy || Keyboard.current == null)
                return;

            if (Keyboard.current.tabKey.wasPressedThisFrame && username != null && password != null)
            {
                var current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                var next = current == username.gameObject ? password : username;
                next.Select();
                next.ActivateInputField();
                return;
            }

            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                LogIn();
        }

        private void ClearErrorMessage(string _)
        {
            if (errorMessage != null && !string.IsNullOrEmpty(errorMessage.text))
                errorMessage.text = string.Empty;
        }

        public void LogIn()
        {
            if (_loading) return;

            var result = _accounts.LogIn(username.text, password.text, out var storage);
            if (result != StageAccountResult.Success)
            {
                errorMessage.text = result == StageAccountResult.StorageUnavailable
                    ? "저장 폴더를 읽을 수 없습니다. 다시 시도해 주세요."
                    : "잘못된 사용자 이름 또는 비밀번호입니다.";
                return;
            }

            StageProgressSession.UseAccount(storage);
            OpenStage(_sceneLoader.SavedProgress);
        }

        public void SignUp()
        {
            if (_loading) return;

            errorMessage.text = _accounts.SignUp(username.text, password.text) switch
            {
                StageAccountResult.Success => "계정을 만들었습니다. 로그인해 주세요.",
                StageAccountResult.DuplicateUsername => "이미 존재하는 계정 이름입니다",
                StageAccountResult.InvalidCredentials => "사용자 이름과 비밀번호를 확인해 주세요.",
                _ => "계정을 저장할 수 없습니다. 다시 시도해 주세요."
            };
        }

        public void PlayAsGuest()
        {
            if (_loading) return;

            StageProgressSession.UseGuest();
            OpenStage(StageProgress.Stage1);
        }

        private void OpenStage(StageProgress progress)
        {
            _loading = _sceneLoader.TryLoadSceneForProgress(progress);
            if (!_loading)
            {
                StageProgressSession.UseGuest();
                errorMessage.text = "스테이지를 열 수 없습니다.";
            }
        }

        public void Quit()
        {
            UnityEngine.Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
