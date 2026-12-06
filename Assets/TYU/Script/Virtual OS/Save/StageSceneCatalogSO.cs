using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 스테이지 진행도 값(0~3)과 로드할 씬 이름을 매핑하는 카탈로그 에셋입니다.
    /// 추후 2스테이지 씬이 완성되면 인스펙터에서 씬 이름만 연결해 코드 수정 없이 확장할 수 있습니다.
    /// </summary>
    [CreateAssetMenu(fileName = "StageSceneCatalog", menuName = "TYU/Save/Stage Scene Catalog")]
    public sealed class StageSceneCatalogSO : ScriptableObject
    {
        [Header("Entry Scene")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Stage Progress Scenes")]
        [Tooltip("0(클리어/새로하기) 또는 1(처음 시작)일 때 로드할 1스테이지 씬 이름")]
        [SerializeField] private string stage1SceneName = "GameScene";

        [Tooltip("2(1스테이지 종료 후 2스테이지 진입 직후)일 때 로드할 2스테이지 씬 이름")]
        [SerializeField] private string stage2SceneName = "Stage2Scene";

        [Tooltip("3(2스테이지 종료 후 마지막 스테이지 진입 직후)일 때 로드할 3스테이지(최종) 씬 이름")]
        [SerializeField] private string finalStageSceneName = "Stage3Scene";

        public string MainMenuSceneName => mainMenuSceneName;
        public string Stage1SceneName => stage1SceneName;
        public string Stage2SceneName => stage2SceneName;
        public string FinalStageSceneName => finalStageSceneName;

        public string GetSceneName(StageProgress progress)
        {
            return progress switch
            {
                StageProgress.ClearedOrNew => stage1SceneName,
                StageProgress.Stage1 => stage1SceneName,
                StageProgress.Stage2 => !string.IsNullOrWhiteSpace(stage2SceneName) ? stage2SceneName : stage1SceneName,
                StageProgress.FinalStage => finalStageSceneName,
                _ => stage1SceneName
            };
        }
    }
}
