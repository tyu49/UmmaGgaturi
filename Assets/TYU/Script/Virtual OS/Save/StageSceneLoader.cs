using UnityEngine;
using UnityEngine.SceneManagement;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 메인 메뉴 UI 버튼(새로하기 / 이어하기 등)에 연결하여 txt 저장 파일 기반으로 해당 스테이지 씬을 로드합니다.
    /// </summary>
    public sealed class StageSceneLoader : MonoBehaviour
    {
        [SerializeField] private StageSceneCatalogSO sceneCatalog;
        [SerializeField] private string saveFileName = TextFileStageProgressStorage.DefaultFileName;

        private IStageProgressStorage _storage;

        public IStageProgressStorage Storage => _storage ??= TextFileStageProgressStorage.CreateDefault(saveFileName);
        public StageProgress SavedProgress => Storage.Load();
        public bool HasSavedProgress => SavedProgress != StageProgress.ClearedOrNew;
        public string SaveFilePath => Storage.FilePath;

        /// <summary>
        /// 테스트나 커스텀 저장소 주입이 필요할 때 사용합니다.
        /// </summary>
        public void InjectStorage(IStageProgressStorage storage)
        {
            _storage = storage;
        }

        /// <summary>
        /// "새로하기" 버튼용: 진행도를 0(ClearedOrNew)으로 초기화한 뒤 1스테이지 씬을 로드합니다.
        /// </summary>
        public void StartNewGame()
        {
            Storage.ResetToNew();
            LoadSceneForProgress(StageProgress.Stage1);
        }

        /// <summary>
        /// "이어하기" 버튼용: 저장 파일의 숫자(0~3)를 읽어 해당하는 스테이지 씬을 로드합니다.
        /// 파일이 없거나 0이면 1스테이지 씬을 로드합니다.
        /// </summary>
        public void ContinueGame()
        {
            LoadSavedStage();
        }

        /// <summary>
        /// 현재 저장 파일의 숫자를 읽어 해당하는 스테이지 씬을 로드합니다.
        /// </summary>
        public void LoadSavedStage()
        {
            StageProgress progress = Storage.Load();
            LoadSceneForProgress(progress);
        }

        /// <summary>
        /// 진행도 정수(0~3)를 지정해 해당 씬을 로드합니다.
        /// </summary>
        public void LoadSpecificStage(int progressValue)
        {
            if (!StageProgressUtility.TryFromInt(progressValue, out StageProgress progress))
            {
                Debug.LogWarning($"[StageSceneLoader] 잘못된 진행도 값({progressValue})입니다. 0~3 사이 값을 사용하세요.", this);
                return;
            }

            LoadSceneForProgress(progress);
        }

        /// <summary>
        /// 진행도 정수(0~3)를 저장 파일에 기록합니다.
        /// </summary>
        public void SaveProgress(int progressValue)
        {
            if (!StageProgressUtility.TryFromInt(progressValue, out StageProgress progress))
            {
                Debug.LogWarning($"[StageSceneLoader] 잘못된 저장 값({progressValue})입니다. 0~3 사이 값을 사용하세요.", this);
                return;
            }

            Storage.Save(progress);
        }

        /// <summary>
        /// 저장 파일을 0(ClearedOrNew)으로 초기화합니다.
        /// </summary>
        public void ResetSaveData()
        {
            Storage.ResetToNew();
        }

        public void LoadSceneForProgress(StageProgress progress)
        {
            if (sceneCatalog == null)
            {
                Debug.LogError("[StageSceneLoader] StageSceneCatalogSO가 연결되지 않았습니다.", this);
                return;
            }

            string sceneName = sceneCatalog.GetSceneName(progress);
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError($"[StageSceneLoader] 진행도 {progress}({(int)progress})에 매핑된 씬 이름이 비어 있습니다.", this);
                return;
            }

            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[StageSceneLoader] 씬 '{sceneName}'이(가) Build Settings에 등록되어 있지 않아 로드할 수 없습니다.", this);
                return;
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }

        [ContextMenu("Log Current Save")]
        private void LogCurrentSave()
        {
            Debug.Log($"[StageSceneLoader] Path={SaveFilePath}, Exists={Storage.Exists()}, Progress={SavedProgress}({(int)SavedProgress})", this);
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
