using UnityEngine;
using UnityEngine.SceneManagement;

namespace TYU.Script.Virtual_OS.Save
{
    public sealed class StageSceneLoader : MonoBehaviour
    {
        [SerializeField] private StageSceneCatalogSO sceneCatalog;
        [SerializeField] private string saveFileName = TextFileStageProgressStorage.DefaultFileName;

        private IStageProgressStorage _storage;

        public IStageProgressStorage Storage => _storage ?? StageProgressSession.Resolve(saveFileName);
        public StageProgress SavedProgress => Storage.Load();
        public bool HasSavedProgress => SavedProgress != StageProgress.ClearedOrNew;
        public string SaveFilePath => Storage.FilePath;

        public void InjectStorage(IStageProgressStorage storage)
        {
            _storage = storage;
        }

        public void StartNewGame()
        {
            Storage.ResetToNew();
            LoadSceneForProgress(StageProgress.Stage1);
        }

        public void ContinueGame()
        {
            LoadSavedStage();
        }

        public void LoadSavedStage()
        {
            StageProgress progress = Storage.Load();
            LoadSceneForProgress(progress);
        }

        public void LoadSpecificStage(int progressValue)
        {
            if (!StageProgressUtility.TryFromInt(progressValue, out StageProgress progress))
            {
                Debug.LogWarning($"[StageSceneLoader] 잘못된 진행도 값({progressValue})입니다. 0~3 사이 값을 사용하세요.", this);
                return;
            }

            LoadSceneForProgress(progress);
        }

        public void SaveProgress(int progressValue)
        {
            if (!StageProgressUtility.TryFromInt(progressValue, out StageProgress progress))
            {
                Debug.LogWarning($"[StageSceneLoader] 잘못된 저장 값({progressValue})입니다. 0~3 사이 값을 사용하세요.", this);
                return;
            }

            Storage.Save(progress);
        }

        public void ResetSaveData()
        {
            Storage.ResetToNew();
        }

        public void LoadSceneForProgress(StageProgress progress) => TryLoadSceneForProgress(progress);

        public bool TryLoadSceneForProgress(StageProgress progress)
        {
            if (sceneCatalog == null)
            {
                Debug.LogError("[StageSceneLoader] StageSceneCatalogSO가 연결되지 않았습니다.", this);
                return false;
            }

            string sceneName = sceneCatalog.GetSceneName(progress);
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError($"[StageSceneLoader] 진행도 {progress}({(int)progress})에 매핑된 씬 이름이 비어 있습니다.", this);
                return false;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[StageSceneLoader] 씬 '{sceneName}'이(가) Build Settings에 등록되어 있지 않아 로드할 수 없습니다.", this);
                return false;
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }

        [ContextMenu("Log Current Save")]
        private void LogCurrentSave()
        {
            Debug.Log($"[StageSceneLoader] Exists={Storage.Exists()}, Progress={SavedProgress}", this);
        }

        [ContextMenu("Load Saved Stage")]
        private void ContextLoadSavedStage()
        {
            if (!UnityEngine.Application.isPlaying)
                return;

            LoadSavedStage();
        }

        [ContextMenu("Save Progress = 0 (ClearedOrNew)")]
        private void ContextSave0() => Storage.Save(StageProgress.ClearedOrNew);

        [ContextMenu("Save Progress = 1 (Stage1)")]
        private void ContextSave1() => Storage.Save(StageProgress.Stage1);

        [ContextMenu("Save Progress = 2 (Stage2)")]
        private void ContextSave2() => Storage.Save(StageProgress.Stage2);

        [ContextMenu("Save Progress = 3 (FinalStage)")]
        private void ContextSave3() => Storage.Save(StageProgress.FinalStage);
    }
}
