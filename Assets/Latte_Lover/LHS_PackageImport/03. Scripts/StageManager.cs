using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public class StageManager : MonoBehaviour
    {
        [SerializeField] private GameObject clearUI;
        [SerializeField] private GameObject loadingUI;
        [SerializeField] private string nextScene;

        private bool isClear;
        private bool isLoading;

        public void Clear()
        {
            if (isClear) return;

            isClear = true;
            clearUI.SetActive(true);
        }

        public void NextStage()
        {
            if (!isClear || isLoading) return;

            isLoading = true;
            loadingUI.SetActive(true);

            try
            {
                SceneManager.LoadSceneAsync(nextScene);
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);

                isLoading = false;
                loadingUI.SetActive(false);
            }
        }

        public void Restart()
        {
            if (isLoading) return;

            SceneManager.LoadSceneAsync(
                SceneManager.GetActiveScene().name);
        }
    }
}