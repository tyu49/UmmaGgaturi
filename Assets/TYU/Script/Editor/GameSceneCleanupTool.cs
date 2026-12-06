#if UNITY_EDITOR
using SUNFISHH.Scripts;
using TYU.Script.Module;
using TYU.Script.Virtual_OS.Combat;
using TYU.Script.Virtual_OS.Mail;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TYU.Script.Editor
{
    /// <summary>
    /// GameScene.unity 및 Virtaul OS.prefab의 중첩 CanvasScaler 중복 제거와 EventSystem 명명을 정리합니다.
    /// </summary>
    public static class GameSceneCleanupTool
    {
        private const string GAME_SCENE_PATH = "Assets/TYU/Scene/GameScene.unity";
        private const string VIRTUAL_OS_PREFAB_PATH = "Assets/TYU/DataBase/Window/Prefab/Virtaul OS.prefab";

        [MenuItem("TYU/Tools/Cleanup GameScene Nested CanvasScalers")]
        public static void Cleanup()
        {
            int removedFromPrefab = CleanupVirtualOsPrefab();
            int removedFromScene = CleanupGameScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameSceneCleanupTool] 완료: Virtaul OS 프리팹 중첩 CanvasScaler {removedFromPrefab}건 제거, GameScene {removedFromScene}건 정리");
        }

        [MenuItem("TYU/Tools/Apply WindowCursorConfinement To TYU Window Prefabs")]
        public static void ApplyCursorConfinementToTyuWindowPrefabs()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/TYU" });
            int modifiedPrefabs = 0;
            int addedComponents = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/TYU/"))
                    continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool dirty = false;
                    var targets = new System.Collections.Generic.HashSet<GameObject>();

                    foreach (var win in root.GetComponentsInChildren<AbstractWindow>(true))
                    {
                        if (win != null)
                            targets.Add(win.gameObject);
                    }

                    foreach (var vwin in root.GetComponentsInChildren<ViewerSequenceWindow>(true))
                    {
                        if (vwin != null)
                            targets.Add(vwin.gameObject);
                    }

                    foreach (var go in targets)
                    {
                        if (go.GetComponent<WindowCursorConfinement>() == null)
                        {
                            go.AddComponent<WindowCursorConfinement>();
                            addedComponents++;
                            dirty = true;
                        }
                    }

                    if (dirty)
                    {
                        if (HasMissingScripts(root))
                        {
                            Debug.LogWarning($"[WindowCursorConfinement] Missing Script가 포함된 프리팹은 건너뜁니다: {path}");
                            continue;
                        }

                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        modifiedPrefabs++;
                        Debug.Log($"[WindowCursorConfinement] 적용: {path}");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[WindowCursorConfinement] 완료: Assets/TYU/ 프리팹 {modifiedPrefabs}개 수정, 컴포넌트 {addedComponents}개 부착");
        }

        private static int CleanupVirtualOsPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(VIRTUAL_OS_PREFAB_PATH) == null)
                return 0;

            int removed = 0;
            var root = PrefabUtility.LoadPrefabContents(VIRTUAL_OS_PREFAB_PATH);
            try
            {
                // Virtaul OS.prefab은 항상 최상위 Root Canvas의 자식으로 배치되므로 내부의 모든 CanvasScaler는 무효한 중복입니다.
                var scalers = root.GetComponentsInChildren<CanvasScaler>(true);
                foreach (var scaler in scalers)
                {
                    if (scaler == null) continue;
                    Object.DestroyImmediate(scaler, true);
                    removed++;
                }

                if (removed > 0)
                    PrefabUtility.SaveAsPrefabAsset(root, VIRTUAL_OS_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return removed;
        }

        private static int CleanupGameScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GAME_SCENE_PATH) == null)
                return 0;

            Scene active = SceneManager.GetActiveScene();
            bool openedAdditively = false;
            Scene target = active;
            if (active.path != GAME_SCENE_PATH)
            {
                target = EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            int changes = 0;
            try
            {
                foreach (var root in target.GetRootGameObjects())
                {
                    // 루트 Canvas를 제외한 모든 중첩 CanvasScaler 제거 (프리팹 인스턴스 외부 오브젝트 대상)
                    var scalers = root.GetComponentsInChildren<CanvasScaler>(true);
                    foreach (var scaler in scalers)
                    {
                        if (scaler == null) continue;
                        if (scaler.transform == root.transform && scaler.GetComponent<Canvas>() != null)
                            continue;
                        if (PrefabUtility.IsPartOfPrefabInstance(scaler))
                            continue;

                        Object.DestroyImmediate(scaler, true);
                        changes++;
                    }

                    // EventSystem을 보유한 루트 GameObject 명명 정리
                    if (root.name == "GameObject" && root.GetComponent<EventSystem>() != null)
                    {
                        root.name = "EventSystem";
                        changes++;
                    }
                }

                // CombatDefeatCoordinator 및 Stage2DefeatHandler 씬 배치 보장
                if (FindInScene<CombatDefeatCoordinator>(target) == null)
                {
                    var go = new GameObject("CombatDefeatCoordinator");
                    SceneManager.MoveGameObjectToScene(go, target);
                    go.AddComponent<CombatDefeatCoordinator>();
                    go.AddComponent<Stage2DefeatHandler>();
                    changes++;
                }
                else
                {
                    var coord = FindInScene<CombatDefeatCoordinator>(target);
                    if (FindInScene<Stage2DefeatHandler>(target) == null)
                    {
                        coord.gameObject.AddComponent<Stage2DefeatHandler>();
                        changes++;
                    }
                }

                // MEMEZ Battle Template/BattleHUD에 근접 투명도 컴포넌트(0.2) 배치 보장
                foreach (var root in target.GetRootGameObjects())
                {
                    var hud = root.transform.Find("MEMEZ Battle Template/BattleHUD");
                    if (hud != null && hud.GetComponent<BattleHudProximityFader>() == null)
                    {
                        hud.gameObject.AddComponent<BattleHudProximityFader>();
                        changes++;
                    }
                }

                if (changes > 0)
                {
                    EditorSceneManager.MarkSceneDirty(target);
                    EditorSceneManager.SaveScene(target);
                }
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(target, true);
            }

            return changes;
        }

        private static bool HasMissingScripts(GameObject root)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject) > 0)
                    return true;
            }
            return false;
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
    }
}
#endif
