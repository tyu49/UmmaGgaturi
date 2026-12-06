#if UNITY_EDITOR
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using TYU.Script.Virtual_OS.Combat;
using TYU.Script.Virtual_OS.GgaturiTok.Stage4;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TYU.Script.Editor
{
    /// <summary>
    /// TestScene.unity에 Stage 4 ILOVEYOU 보스전 컨트롤러, CombatSYS 규격 플레이어 템플릿,
    /// UIEffectCamera, EffectPoolManager, CombatDefeatCoordinator를 배치 및 연결합니다.
    /// </summary>
    public static class TestSceneIloveYouSetupTool
    {
        private const string TEST_SCENE_PATH = "Assets/TYU/Scene/TestScene.unity";
        private const string GAME_SCENE_PATH = "Assets/TYU/Scene/GameScene.unity";
        private const string BOSS_PREFAB_PATH = "Assets/TYU/DataBase/GgaturiTok/Last/Boss_ILOVEYOU.prefab";
        private const string FX_DIR = "Assets/TYU/DataBase/GgaturiTok/Last/FX";
        private const string PLAYER_PREFAB_PATH = "Assets/SUNFISHH/Prefabs/Player/Player.prefab";
        private const string BATTLE_HUD_PREFAB_PATH = "Assets/SUNFISHH/Prefabs/UI/BattleHUD.prefab";
        private const string OVERLAY_SHADER_NAME = "SUNFISHH/EffectOverlay";

        private static readonly Vector2 VirtualOsSize = new(1440f, 1080f);
        private static readonly Vector2 DesktopWorkAreaSize = new(1440f, 1030f);
        private static readonly Vector2 DesktopWorkAreaCenter = new(0f, 25f);
        private const float CombatWindowsScale = 0.75f;

        private static readonly string[] WeaponPrefabPaths =
        {
            "Assets/SUNFISHH/Prefabs/Player/Weapon/SprayWeapon.prefab",
            "Assets/SUNFISHH/Prefabs/Player/Weapon/CloneWeapon.prefab",
            "Assets/SUNFISHH/Prefabs/Player/Weapon/FirewallWeapon.prefab",
            "Assets/SUNFISHH/Prefabs/Player/Weapon/BeamWeapon.prefab"
        };

        private const string COMBAT_CURSOR_SPRITE_GUID = "a72973bb61ff1794ba280fd5f17d7ac1";

        [MenuItem("TYU/Stage4/Setup GameScene Battle & ILOVEYOU")]
        public static void SetupGameScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GAME_SCENE_PATH) == null)
            {
                Debug.LogError($"[TestSceneIloveYouSetupTool] 씬을 찾을 수 없습니다: {GAME_SCENE_PATH}");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            bool openedAdditively = false;
            Scene target = active;
            if (active.path != GAME_SCENE_PATH)
            {
                target = EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            try
            {
                Canvas rootCanvas = null;
                foreach (var root in target.GetRootGameObjects())
                {
                    if (root.TryGetComponent<Canvas>(out var c))
                    {
                        rootCanvas = c;
                        break;
                    }
                }

                if (rootCanvas == null)
                {
                    Debug.LogError("[TestSceneIloveYouSetupTool] GameScene에서 루트 Canvas를 찾지 못했습니다.");
                    return;
                }

                var rootScaler = rootCanvas.GetComponent<CanvasScaler>();

                // 1) 이전 전투 스테이지(MEMEZ, Bonzi)가 일반 배경화면(Virtaul OS 1440x1080) 크기 유지 + 작업표시줄 표시 + 화면 밖 검은색 유지
                ConfigureBattleTemplateLayout(rootCanvas.transform.Find("MEMEZ Battle Template") as RectTransform);
                ConfigureBattleTemplateLayout(rootCanvas.transform.Find("Bonzi Battle Template") as RectTransform);
                EnsureBattleDesktopPreserver(target, rootCanvas.transform);
                EnsureVirtualOSLetterbox(target, rootCanvas);

                // 2) CombatDefeatCoordinator 보장
                if (FindInScene<CombatDefeatCoordinator>(target) == null)
                {
                    var go = new GameObject("CombatDefeatCoordinator");
                    SceneManager.MoveGameObjectToScene(go, target);
                    go.AddComponent<CombatDefeatCoordinator>();
                }

                // 3) CombatSYS 규격 ILOVEYOU Player Template 생성/갱신
                var playerTemplate = EnsureCombatSysPlayerTemplate(rootCanvas.transform);

                // 4) ILOVEYOU Battle Controller 배치 및 연결 (FX는 전투 시작 시 동적 생성으로 1·2스테이지와 충돌 방지)
                var battleCtrl = FindInScene<ILoveYouGameBattle>(target);
                if (battleCtrl == null)
                {
                    var go = new GameObject("ILOVEYOU Battle Controller");
                    SceneManager.MoveGameObjectToScene(go, target);
                    battleCtrl = go.AddComponent<ILoveYouGameBattle>();
                }

                var bossPrefab = AssetDatabase.LoadAssetAtPath<Boss_ILOVEYOU>(BOSS_PREFAB_PATH);
                var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BATTLE_HUD_PREFAB_PATH);
                var overlayShader = Shader.Find(OVERLAY_SHADER_NAME);
                var collectedFx = CollectStage4AndWeaponEffects();

                var soBattle = new SerializedObject(battleCtrl);
                SetProp(soBattle, "desktopCanvas", rootCanvas);
                SetProp(soBattle, "desktopScaler", rootScaler);
                SetProp(soBattle, "bossPrefab", bossPrefab);
                SetProp(soBattle, "playerTemplate", playerTemplate);
                SetProp(soBattle, "battleHudPrefab", hudPrefab);
                if (overlayShader != null)
                    SetProp(soBattle, "fxOverlayShader", overlayShader);

                var fxArr = soBattle.FindProperty("prewarmEffects");
                if (fxArr != null && fxArr.isArray)
                {
                    fxArr.arraySize = collectedFx.Count;
                    for (int i = 0; i < collectedFx.Count; i++)
                        fxArr.GetArrayElementAtIndex(i).objectReferenceValue = collectedFx[i];
                }
                soBattle.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(target);
                EditorSceneManager.SaveScene(target);
                Debug.Log($"[TestSceneIloveYouSetupTool] GameScene 이전 전투 배경/작업표시줄 유지 + ILOVEYOU 보스전 셋업 완료 (FX {collectedFx.Count}종)!");
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(target, true);
            }
        }

        private static void ConfigureBattleTemplateLayout(RectTransform templateRoot)
        {
            if (templateRoot == null)
                return;

            // 전투 화면의 전체 크기를 Virtaul OS 전체 크기(1440x1080)와 동일하게 맞춥니다.
            templateRoot.anchorMin = new Vector2(0.5f, 0.5f);
            templateRoot.anchorMax = new Vector2(0.5f, 0.5f);
            templateRoot.pivot = new Vector2(0.5f, 0.5f);
            templateRoot.sizeDelta = VirtualOsSize;
            templateRoot.anchoredPosition = Vector2.zero;
            templateRoot.localScale = Vector3.one;

            // CombatWindows의 실제 화면 크기가 작업표시줄 위 영역(1440x1030)을 꽉 채우도록
            // (1440/0.75 = 1920, 1030/0.75 = 1373.333) 크기에 0.75 등비 스케일을 적용합니다.
            // 이를 통해 창 최대화(MaxWindow)와 창 표류(WindowDriftPattern)도 정확히 1440x1030 영역에 일치합니다.
            var combatWindows = templateRoot.Find("CombatWindows") as RectTransform;
            if (combatWindows != null)
            {
                combatWindows.anchorMin = new Vector2(0.5f, 0.5f);
                combatWindows.anchorMax = new Vector2(0.5f, 0.5f);
                combatWindows.pivot = new Vector2(0.5f, 0.5f);
                combatWindows.sizeDelta = new Vector2(
                    DesktopWorkAreaSize.x / CombatWindowsScale,
                    DesktopWorkAreaSize.y / CombatWindowsScale);
                combatWindows.anchoredPosition = DesktopWorkAreaCenter;
                combatWindows.localScale = new Vector3(CombatWindowsScale, CombatWindowsScale, 1f);
            }

            // BattleHUD도 Virtaul OS 크기(1440x1080)에 꽉 차도록 맞춥니다.
            var battleHud = templateRoot.Find("BattleHUD") as RectTransform;
            if (battleHud != null)
            {
                battleHud.anchorMin = Vector2.zero;
                battleHud.anchorMax = Vector2.one;
                battleHud.pivot = new Vector2(0.5f, 0.5f);
                battleHud.offsetMin = Vector2.zero;
                battleHud.offsetMax = Vector2.zero;
                battleHud.localScale = Vector3.one;
            }
        }

        private static void EnsureVirtualOSLetterbox(Scene target, Canvas rootCanvas)
        {
            var virtualOs = rootCanvas.transform.Find("Virtaul OS") as RectTransform;
            if (virtualOs == null)
                return;

            var letterbox = FindInScene<VirtualOSLetterbox>(target);
            if (letterbox == null)
            {
                var go = new GameObject("VirtualOSLetterbox");
                SceneManager.MoveGameObjectToScene(go, target);
                letterbox = go.AddComponent<VirtualOSLetterbox>();
            }

            var so = new SerializedObject(letterbox);
            SetProp(so, "desktopCanvas", rootCanvas);
            SetProp(so, "virtualOsRect", virtualOs);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureBattleDesktopPreserver(Scene target, Transform canvasRoot)
        {
            var virtualOs = canvasRoot.Find("Virtaul OS");
            if (virtualOs == null)
                return;

            var desktopGroup = virtualOs.GetComponent<CanvasGroup>();
            var taskBar = virtualOs.Find("TaskBarCvs");
            if (taskBar != null)
            {
                if (!taskBar.TryGetComponent<CanvasGroup>(out var tbGroup))
                    tbGroup = taskBar.gameObject.AddComponent<CanvasGroup>();
                tbGroup.ignoreParentGroups = true;
                tbGroup.alpha = 1f;

                // Screen Space - Overlay 전환 시 Z 클리핑 방지 (TaskBar (1) 등의 비정상 Z 좌표 정규화)
                for (int i = 0; i < taskBar.childCount; i++)
                {
                    var child = taskBar.GetChild(i);
                    var lp = child.localPosition;
                    if (Mathf.Abs(lp.z) > 0.01f)
                        child.localPosition = new Vector3(lp.x, lp.y, 0f);
                }
            }

            var preserver = FindInScene<BattleDesktopPreserver>(target);
            if (preserver == null)
            {
                var go = new GameObject("BattleDesktopPreserver");
                SceneManager.MoveGameObjectToScene(go, target);
                preserver = go.AddComponent<BattleDesktopPreserver>();
            }

            var so = new SerializedObject(preserver);
            SetProp(so, "desktopGroup", desktopGroup);
            SetProp(so, "taskBarRoot", taskBar != null ? taskBar.gameObject : null);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<EffectPlayer> CollectStage4AndWeaponEffects()
        {
            var list = new List<EffectPlayer>();

            string[] iloveyouGuids = AssetDatabase.FindAssets("t:Prefab", new[] { FX_DIR });
            foreach (string g in iloveyouGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var ep = AssetDatabase.LoadAssetAtPath<EffectPlayer>(path);
                if (ep != null && !list.Contains(ep))
                    list.Add(ep);
            }

            foreach (string wPath in WeaponPrefabPaths)
            {
                var wObj = AssetDatabase.LoadAssetAtPath<GameObject>(wPath);
                if (wObj == null) continue;
                foreach (var comp in wObj.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (comp == null) continue;
                    var soComp = new SerializedObject(comp);
                    var it = soComp.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference
                            && it.objectReferenceValue is EffectPlayer ep
                            && !list.Contains(ep))
                        {
                            list.Add(ep);
                        }
                    }
                }
            }

            return list;
        }

        [MenuItem("TYU/Stage4/Setup ILOVEYOU In TestScene")]
        public static void SetupTestScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TEST_SCENE_PATH) == null)
            {
                Debug.LogError($"[TestSceneIloveYouSetupTool] 씬을 찾을 수 없습니다: {TEST_SCENE_PATH}");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            bool openedAdditively = false;
            Scene target = active;
            if (active.path != TEST_SCENE_PATH)
            {
                target = EditorSceneManager.OpenScene(TEST_SCENE_PATH, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            try
            {
                // 1) 루트 Canvas 확보
                Canvas rootCanvas = null;
                foreach (var root in target.GetRootGameObjects())
                {
                    if (root.TryGetComponent<Canvas>(out var c))
                    {
                        rootCanvas = c;
                        break;
                    }
                }

                if (rootCanvas == null)
                {
                    Debug.LogError("[TestSceneIloveYouSetupTool] TestScene에서 루트 Canvas를 찾지 못했습니다.");
                    return;
                }

                var rootScaler = rootCanvas.GetComponent<CanvasScaler>();

                // 2) 씬 루트에 UIEffectCamera 배치 (CombatSYS와 동일하게 sortingOrder = 5)
                var fxCam = FindInScene<UIEffectCamera>(target);
                if (fxCam == null)
                {
                    var go = new GameObject("UIEffectCamera");
                    SceneManager.MoveGameObjectToScene(go, target);
                    fxCam = go.AddComponent<UIEffectCamera>();
                }
                else if (fxCam.transform.parent != null)
                {
                    fxCam.transform.SetParent(null, false);
                }

                var soCam = new SerializedObject(fxCam);
                SetProp(soCam, "pixelsPerUnit", 100f);
                SetProp(soCam, "sortingOrder", 5);
                var overlayShader = Shader.Find(OVERLAY_SHADER_NAME);
                if (overlayShader != null)
                    SetProp(soCam, "overlayShader", overlayShader);
                soCam.ApplyModifiedPropertiesWithoutUndo();

                // 3) 씬 루트에 EffectPoolManager 배치 + ILOVEYOU 12종 + Beam 등 플레이어 무기 FX 프리워밍 등록
                var pool = FindInScene<EffectPoolManager>(target);
                if (pool == null)
                {
                    var go = new GameObject("EffectPoolManager");
                    SceneManager.MoveGameObjectToScene(go, target);
                    pool = go.AddComponent<EffectPoolManager>();
                }
                else if (pool.transform.parent != null)
                {
                    pool.transform.SetParent(null, false);
                }

                RegisterPrewarmEffects(pool);

                // 4) 씬 루트에 CombatDefeatCoordinator 배치
                if (FindInScene<CombatDefeatCoordinator>(target) == null)
                {
                    var go = new GameObject("CombatDefeatCoordinator");
                    SceneManager.MoveGameObjectToScene(go, target);
                    go.AddComponent<CombatDefeatCoordinator>();
                }

                // 5) Canvas 아래에 CombatSYS 규격 비활성 Player Template 생성/갱신
                var playerTemplate = EnsureCombatSysPlayerTemplate(rootCanvas.transform);

                // 6) 씬 루트에 ILOVEYOU Battle Controller 배치 및 참조 연결
                var battleCtrl = FindInScene<ILoveYouGameBattle>(target);
                if (battleCtrl == null)
                {
                    var go = new GameObject("ILOVEYOU Battle Controller");
                    SceneManager.MoveGameObjectToScene(go, target);
                    battleCtrl = go.AddComponent<ILoveYouGameBattle>();
                }

                var bossPrefab = AssetDatabase.LoadAssetAtPath<Boss_ILOVEYOU>(BOSS_PREFAB_PATH);
                var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BATTLE_HUD_PREFAB_PATH);

                var soBattle = new SerializedObject(battleCtrl);
                SetProp(soBattle, "desktopCanvas", rootCanvas);
                SetProp(soBattle, "desktopScaler", rootScaler);
                SetProp(soBattle, "bossPrefab", bossPrefab);
                SetProp(soBattle, "playerTemplate", playerTemplate);
                SetProp(soBattle, "battleHudPrefab", hudPrefab);
                soBattle.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(target);
                EditorSceneManager.SaveScene(target);
                Debug.Log("[TestSceneIloveYouSetupTool] TestScene ILOVEYOU 보스전 셋업 완료!");
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(target, true);
            }
        }

        private static PlayerAgent EnsureCombatSysPlayerTemplate(Transform canvasRoot)
        {
            var existing = canvasRoot.Find("ILOVEYOU Player Template");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH);
            if (playerPrefab == null)
            {
                Debug.LogError($"[TestSceneIloveYouSetupTool] Player 프리팹을 찾을 수 없습니다: {PLAYER_PREFAB_PATH}");
                return null;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, canvasRoot);
            inst.name = "ILOVEYOU Player Template";
            inst.SetActive(false);

            // CombatSYS와 동일하게 구 AttackEffect 제거 (무기 프리팹들이 각자 시각 이펙트 보유)
            var oldAttackEffect = inst.transform.Find("AttackEffect");
            if (oldAttackEffect != null)
                oldAttackEffect.gameObject.SetActive(false);

            // 플레이어 커서가 보스·말풍선(sortingOrder=0) 뒤로 숨지 않도록 sortingOrder = 2로 설정합니다.
            if (inst.TryGetComponent<Canvas>(out var playerCanvas))
            {
                playerCanvas.overrideSorting = true;
                playerCanvas.sortingOrder = 2;
            }

            // CombatSYS와 동일한 손가락 커서 스프라이트 적용
            string cursorPath = AssetDatabase.GUIDToAssetPath(COMBAT_CURSOR_SPRITE_GUID);
            var cursorSprite = !string.IsNullOrEmpty(cursorPath) ? AssetDatabase.LoadAssetAtPath<Sprite>(cursorPath) : null;
            var bodyImg = inst.transform.Find("Image")?.GetComponent<Image>();
            if (bodyImg != null && cursorSprite != null)
                bodyImg.sprite = cursorSprite;

            // CombatSYS와 동일한 4개 무기 프리팹(Spray, Clone, Firewall, Beam) 및 _weaponParent 연결
            var agent = inst.GetComponent<PlayerAgent>();
            if (agent != null)
            {
                var so = new SerializedObject(agent);
                var weaponParent = inst.transform.Find("Weapon");
                if (weaponParent != null)
                    SetProp(so, "_weaponParent", weaponParent);

                var weaponsProp = so.FindProperty("_weaponPrefabs");
                if (weaponsProp != null && weaponsProp.isArray)
                {
                    var loaded = new List<AbstractWeapon>();
                    foreach (string wPath in WeaponPrefabPaths)
                    {
                        var w = AssetDatabase.LoadAssetAtPath<AbstractWeapon>(wPath);
                        if (w != null)
                            loaded.Add(w);
                    }

                    weaponsProp.arraySize = loaded.Count;
                    for (int i = 0; i < loaded.Count; i++)
                        weaponsProp.GetArrayElementAtIndex(i).objectReferenceValue = loaded[i];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return agent;
        }

        private static void RegisterPrewarmEffects(EffectPoolManager pool)
        {
            var soPool = new SerializedObject(pool);
            var propArr = soPool.FindProperty("prewarmEffects");
            if (propArr == null || !propArr.isArray)
                return;

            var list = new List<EffectPlayer>();
            for (int i = 0; i < propArr.arraySize; i++)
            {
                var existing = propArr.GetArrayElementAtIndex(i).objectReferenceValue as EffectPlayer;
                if (existing != null && !list.Contains(existing))
                    list.Add(existing);
            }

            // 1) Stage 4 ILOVEYOU 전용 FX 12종
            string[] iloveyouGuids = AssetDatabase.FindAssets("t:Prefab", new[] { FX_DIR });
            foreach (string g in iloveyouGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var ep = AssetDatabase.LoadAssetAtPath<EffectPlayer>(path);
                if (ep != null && !list.Contains(ep))
                    list.Add(ep);
            }

            // 2) BeamWeapon 등 플레이어 무기 FX(프리팹에서 참조하는 EffectPlayer 자동 수집)
            foreach (string wPath in WeaponPrefabPaths)
            {
                var wObj = AssetDatabase.LoadAssetAtPath<GameObject>(wPath);
                if (wObj == null) continue;
                foreach (var comp in wObj.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (comp == null) continue;
                    var soComp = new SerializedObject(comp);
                    var it = soComp.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference
                            && it.objectReferenceValue is EffectPlayer ep
                            && !list.Contains(ep))
                        {
                            list.Add(ep);
                        }
                    }
                }
            }

            propArr.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                propArr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            soPool.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetProp(SerializedObject so, string name, Object value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void SetProp(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetProp(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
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
