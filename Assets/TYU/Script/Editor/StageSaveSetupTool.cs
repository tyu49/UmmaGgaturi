#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TYU.Script.Virtual_OS.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TYU.Script.Editor
{
    /// <summary>
    /// 스테이지 진행도 txt 저장 시스템의 카탈로그 에셋, 3번 씬(Stage3Scene), 2번 씬 스텁(Stage2Scene),
    /// MainMenu 로더, 각 스테이지 씬의 진행도 기록기, Build Settings를 일괄 구성합니다.
    /// </summary>
    public static class StageSaveSetupTool
    {
        private const string CATALOG_DIR = "Assets/TYU/DataBase/Save";
        private const string CATALOG_PATH = CATALOG_DIR + "/StageSceneCatalog.asset";

        private const string MAIN_MENU_SCENE = "Assets/TYU/Scene/MainMenu.unity";
        private const string STAGE1_SCENE = "Assets/TYU/Scene/GameScene.unity";
        private const string STAGE2_SCENE = "Assets/TYU/Scene/Stage2Scene.unity";
        private const string STAGE3_SCENE = "Assets/TYU/Scene/Stage3Scene.unity";
        private const string STAGE3_SOURCE_SCENE = "Assets/TYU/Scene/TestScene.unity";

        [MenuItem("TYU/Save/Setup Stage Save System & Scenes")]
        public static void SetupAll()
        {
            var catalog = EnsureCatalogAsset();
            EnsureStage2StubScene();
            EnsureStage3SceneFromTestScene();

            ConfigureMainMenuScene(catalog);
            ConfigureStageScene(
                STAGE1_SCENE,
                progressOnEnter: StageProgress.Stage1,
                saveStage2OnStage1Clear: true,
                saveFinalStageOnStage2Clear: false,
                resetToZeroOnStage4Recovery: false,
                addStage3EntryTrigger: false);
            ConfigureStageScene(
                STAGE2_SCENE,
                progressOnEnter: StageProgress.Stage2,
                saveStage2OnStage1Clear: false,
                saveFinalStageOnStage2Clear: true,
                resetToZeroOnStage4Recovery: false,
                addStage3EntryTrigger: false);
            ConfigureStageScene(
                STAGE3_SCENE,
                progressOnEnter: StageProgress.FinalStage,
                saveStage2OnStage1Clear: false,
                saveFinalStageOnStage2Clear: false,
                resetToZeroOnStage4Recovery: true,
                addStage3EntryTrigger: true);

            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[StageSaveSetupTool] 스테이지 진행도 저장 시스템, 3번 씬(Stage3Scene), Build Settings 셋업 완료!");
        }

        [MenuItem("TYU/Save/Log Save File Path & Value")]
        public static void LogSaveInfo()
        {
            var storage = TextFileStageProgressStorage.CreateDefault();
            Debug.Log($"[StageSave] Path={storage.FilePath}, Exists={storage.Exists()}, Progress={storage.Load()}({(int)storage.Load()})");
        }

        [MenuItem("TYU/Save/Set Progress = 0 (ClearedOrNew)")]
        public static void SetProgress0() => TextFileStageProgressStorage.CreateDefault().Save(StageProgress.ClearedOrNew);

        [MenuItem("TYU/Save/Set Progress = 1 (Stage1)")]
        public static void SetProgress1() => TextFileStageProgressStorage.CreateDefault().Save(StageProgress.Stage1);

        [MenuItem("TYU/Save/Set Progress = 2 (Stage2)")]
        public static void SetProgress2() => TextFileStageProgressStorage.CreateDefault().Save(StageProgress.Stage2);

        [MenuItem("TYU/Save/Set Progress = 3 (FinalStage)")]
        public static void SetProgress3() => TextFileStageProgressStorage.CreateDefault().Save(StageProgress.FinalStage);

        private static StageSceneCatalogSO EnsureCatalogAsset()
        {
            if (!AssetDatabase.IsValidFolder(CATALOG_DIR))
            {
                Directory.CreateDirectory(CATALOG_DIR);
                AssetDatabase.Refresh();
            }

            var catalog = AssetDatabase.LoadAssetAtPath<StageSceneCatalogSO>(CATALOG_PATH);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<StageSceneCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            var so = new SerializedObject(catalog);
            SetString(so, "mainMenuSceneName", Path.GetFileNameWithoutExtension(MAIN_MENU_SCENE));
            SetString(so, "stage1SceneName", Path.GetFileNameWithoutExtension(STAGE1_SCENE));
            SetString(so, "stage2SceneName", Path.GetFileNameWithoutExtension(STAGE2_SCENE));
            SetString(so, "finalStageSceneName", Path.GetFileNameWithoutExtension(STAGE3_SCENE));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void EnsureStage2StubScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(STAGE2_SCENE) != null)
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene, STAGE2_SCENE);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
        }

        private static void EnsureStage3SceneFromTestScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(STAGE3_SCENE) != null)
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(STAGE3_SOURCE_SCENE) == null)
            {
                Debug.LogError($"[StageSaveSetupTool] 원본 씬을 찾을 수 없습니다: {STAGE3_SOURCE_SCENE}");
                return;
            }

            AssetDatabase.CopyAsset(STAGE3_SOURCE_SCENE, STAGE3_SCENE);
            AssetDatabase.Refresh();
        }

        private static void ConfigureMainMenuScene(StageSceneCatalogSO catalog)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MAIN_MENU_SCENE) == null)
            {
                Debug.LogWarning($"[StageSaveSetupTool] MainMenu 씬을 찾을 수 없습니다: {MAIN_MENU_SCENE}");
                return;
            }

            WithScene(MAIN_MENU_SCENE, scene =>
            {
                var loader = FindInScene<StageSceneLoader>(scene);
                if (loader == null)
                {
                    var go = new GameObject("StageSceneLoader");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    loader = go.AddComponent<StageSceneLoader>();
                }

                var so = new SerializedObject(loader);
                so.FindProperty("sceneCatalog").objectReferenceValue = catalog;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void ConfigureStageScene(
            string scenePath,
            StageProgress progressOnEnter,
            bool saveStage2OnStage1Clear,
            bool saveFinalStageOnStage2Clear,
            bool resetToZeroOnStage4Recovery,
            bool addStage3EntryTrigger)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"[StageSaveSetupTool] 씬을 찾을 수 없습니다: {scenePath}");
                return;
            }

            WithScene(scenePath, scene =>
            {
                var recorder = FindInScene<StageProgressRecorder>(scene);
                if (recorder == null)
                {
                    var go = new GameObject("StageProgressRecorder");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    recorder = go.AddComponent<StageProgressRecorder>();
                }

                var so = new SerializedObject(recorder);
                so.FindProperty("saveOnEnter").boolValue = true;
                so.FindProperty("progressOnEnter").enumValueIndex = (int)progressOnEnter;
                so.FindProperty("saveStage2OnStage1Clear").boolValue = saveStage2OnStage1Clear;
                so.FindProperty("saveFinalStageOnStage2Clear").boolValue = saveFinalStageOnStage2Clear;
                so.FindProperty("resetToZeroOnStage4Recovery").boolValue = resetToZeroOnStage4Recovery;
                so.ApplyModifiedPropertiesWithoutUndo();

                if (addStage3EntryTrigger && FindInScene<Stage3SceneEntryTrigger>(scene) == null)
                {
                    var triggerGo = new GameObject("Stage3SceneEntryTrigger");
                    SceneManager.MoveGameObjectToScene(triggerGo, scene);
                    triggerGo.AddComponent<Stage3SceneEntryTrigger>();
                }
            });
        }

        private static void RegisterBuildScenes()
        {
            var required = new[]
            {
                MAIN_MENU_SCENE,
                STAGE1_SCENE,
                STAGE2_SCENE,
                STAGE3_SCENE
            };

            var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var result = new List<EditorBuildSettingsScene>();
            var added = new HashSet<string>();

            foreach (string path in required)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    continue;
                result.Add(new EditorBuildSettingsScene(path, true));
                added.Add(path);
            }

            foreach (var entry in existing)
            {
                if (entry == null || string.IsNullOrEmpty(entry.path) || added.Contains(entry.path))
                    continue;
                result.Add(entry);
                added.Add(entry.path);
            }

            EditorBuildSettings.scenes = result.ToArray();
        }

        private static void WithScene(string scenePath, System.Action<Scene> action)
        {
            Scene active = SceneManager.GetActiveScene();
            bool openedAdditively = active.path != scenePath;
            Scene target = openedAdditively
                ? EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive)
                : active;

            try
            {
                action(target);
                EditorSceneManager.MarkSceneDirty(target);
                EditorSceneManager.SaveScene(target);
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(target, true);
            }
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static void SetString(SerializedObject so, string propName, string value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
                prop.stringValue = value;
        }
    }
}
#endif
