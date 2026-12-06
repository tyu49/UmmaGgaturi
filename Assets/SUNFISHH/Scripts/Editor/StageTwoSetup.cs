using System.IO;
using System.Linq;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Enemy.Bonzi;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.Stage.Objects;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Virus;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using TYU.Script.Virtual_OS.Virus.Viruses;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static SUNFISHH.Scripts.EditorTool.StageOneSetup;

namespace SUNFISHH.Scripts.EditorTool
{
    public static class StageTwoSetup
    {
        private const string ROOT = "Assets/SUNFISHH";
        private const string ENEMY_BASE = ROOT + "/Prefabs/Enemy/Enemy.prefab";
        private const string ENEMY_SHOT = ROOT + "/Prefabs/Enemy/EnemyShot.prefab";
        private const string MEMZ_POPUP = ROOT + "/Prefabs/Boss/ErrorPopup.prefab";
        private const string ART_POPUP = "Assets/_UmmaGgaturi_Resourse/Prefab/NyanCat/Nyancat_Panel_SystemError.prefab";
        private const string CIRCLE_SPRITE = "Assets/Latte_Lover/LHS_PackageImport/04. Textures/CIrcle1.png";
        private const string BONZI_SPRITE = "Assets/TYU/Sprite/BonjiBuddy/bonzi_idle.png";
        private const string POSE_DIR = "Assets/TYU/Sprite/BonjiBuddy/";
        private const string BUBBLE_SPRITE = "Assets/TYU/Sprite/BonjiBuddy/exec-d6a5f459-b247-45fa-965a-4ce43814f972.png";
        private const string BANANA_SPRITE = ROOT + "/Art/banana_32x32.png";
        private const string BATTLE_TEMPLATE = "Bonzi Battle Template";
        private const string VIEWER_PANEL = ROOT + "/Prefabs/UI/BattlePanel2.prefab";
        private const string NOBLOX = "Noblox";
        private const string VIEWER_NAME = "3D Viewer";
        private const string START_TITLE = "FINAL WAVE - BonziBUDDY";

        private const string BOSS_DATA = ROOT + "/Data/Boss/BonziBoss.asset";
        private const string MINI_DATA = ROOT + "/Data/Boss/MiniBuddy.asset";
        private const string PATTERN_SETTINGS = ROOT + "/Data/Boss/BonziPatternSettings.asset";
        private const string STAGE_ONE = ROOT + "/Data/Stage/StageOneSettings.asset";
        private const string STAGE_SETTINGS = ROOT + "/Data/Stage/StageTwoSettings.asset";
        private const string CHANNEL = ROOT + "/Data/Stage/SecondBattle.asset";
        private const string BONZI_CANVAS = "Assets/TYU/DataBase/Virus/BonziBuddy/BonjiBuddyCanvas.prefab";
        private const string RED_PROFILE = "Assets/TYU/DataBase/Virus/BonziBuddy/BonziBuddyRedVolumeProfile.asset";

        private const string BOSS_PREFAB = ROOT + "/Prefabs/Enemy/Boss/BonziBoss.prefab";
        private const string BONZI_DIR = ROOT + "/Prefabs/Boss/Bonzi";
        private const string AD_PREFAB = BONZI_DIR + "/AdPopup.prefab";
        private const string BANANA_PREFAB = BONZI_DIR + "/Banana.prefab";
        private const string HEY_PREFAB = BONZI_DIR + "/HeyShockwave.prefab";
        private const string MINI_PREFAB = BONZI_DIR + "/MiniBuddy.prefab";

        private const int RANGE_LAYER = 1 << 10;
        private const float SPEED_UNIT = 80f;
        private static readonly Vector2 REF_SCREEN = new(1920f, 1080f);
        private static readonly Color PURPLE = new(0.55f, 0.25f, 0.85f, 1f);

        [MenuItem("SUNFISHH/Stage2/All (Data + Prefabs + Scene)")]
        public static void All()
        {
            CreateData();
            CreatePrefabs();
            SetupScene();
        }

        #region Data

        [MenuItem("SUNFISHH/Stage2/1. Create Data")]
        public static void CreateData()
        {
            var boss = LoadOrCreate<EnemyDataSO>(BOSS_DATA);
            SetData(boss, "BonziBUDDY", 935, 1.8f, 16, 1f);
            Set(boss, B("DetectRange"), 3000f);
            Set(boss, B("AttackRange"), 60f);
            Set(boss, B("DeadDestroyDelay"), 1f);
            Set(boss, B("Xp"), 0);

            var mini = LoadOrCreate<EnemyDataSO>(MINI_DATA);
            SetData(mini, "MiniBuddy", 20, 2.2f, 6, 1.2f);
            Set(mini, B("DisplayName"), "가짜 도우미");
            Set(mini, B("DetectRange"), 600f);
            Set(mini, B("AttackRange"), 60f);
            Set(mini, B("HitStunTime"), 0.2f);
            Set(mini, B("KnockbackDistance"), 20f);
            Set(mini, B("DeadDestroyDelay"), 0.5f);
            Set(mini, B("Xp"), 1);

            LoadOrCreate<BonziPatternSettingsSO>(PATTERN_SETTINGS);
            if (AssetDatabase.LoadAssetAtPath<StageSettingsSO>(STAGE_SETTINGS) == null)
                AssetDatabase.CopyAsset(STAGE_ONE, STAGE_SETTINGS);
            SyncStageSettings();

            AssetDatabase.SaveAssets();
            Debug.Log("[StageTwoSetup] 데이터 생성 완료");
        }

        private static void SyncStageSettings()
        {
            var one = AssetDatabase.LoadAssetAtPath<StageSettingsSO>(STAGE_ONE);
            var two = AssetDatabase.LoadAssetAtPath<StageSettingsSO>(STAGE_SETTINGS);
            Set(two, B("IntroTime"), one.IntroTime);
            Set(two, B("IntroTitle"), one.IntroTitle);
            Set(two, B("IntroSubFormat"), one.IntroSubFormat);
            Set(two, B("StartTitle"), START_TITLE);
            Set(two, B("StartSub"), one.StartSub);

            var so = new SerializedObject(two);
            var windows = so.FindProperty(B("Windows"));
            for (int i = 0; i < windows.arraySize; ++i)
            {
                var displayName = windows.GetArrayElementAtIndex(i).FindPropertyRelative("displayName");
                if (displayName.stringValue == NOBLOX) displayName.stringValue = VIEWER_NAME;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(two);
        }

        private static void SetData(EnemyDataSO data, string enemyName, int hp, float speed, int damage, float coolTime)
        {
            Set(data, B("EnemyName"), enemyName);
            Set(data, B("DisplayName"), enemyName);
            Set(data, B("MaxHp"), hp);
            Set(data, B("MoveSpeed"), speed * SPEED_UNIT);
            Set(data, B("AttackDamage"), damage);
            Set(data, B("AttackCoolTime"), coolTime);
            Set(data, B("KnockbackDistance"), 0f);
            Set(data, B("HitStunTime"), 0f);
            Set(data, B("CanProliferate"), false);
        }

        #endregion

        #region Prefabs

        [MenuItem("SUNFISHH/Stage2/2. Create Prefabs")]
        public static void CreatePrefabs()
        {
            CreateAdPopup();
            CreateBanana();
            CreateHey();
            CreateMini();
            CreateBoss();
            AssetDatabase.SaveAssets();
            Debug.Log("[StageTwoSetup] 프리팹 생성 완료");
        }

        private static void CreateAdPopup()
        {
            var inst = InstantiateVariantSource(ART_POPUP, "AdPopup");
            FixCenter((RectTransform)inst.transform);
            var popup = GetOrAdd<AdPopup>(inst);
            var title = Find<TMP_Text>(inst, "Background_TitleBar/Text_Title");
            var message = Find<TMP_Text>(inst, "Text_Message");
            Set(popup, "closeButton", Find<Button>(inst, "Background_TitleBar/Button_Close"));
            Set(popup, "titleText", title);
            Set(popup, "messageText", message);
            if (title != null) title.text = "BonziBUDDY";
            if (message != null) message.text = "무료 서비스를 이용하시겠습니까?";

            if (inst.TryGetComponent(out Image frame)) frame.color = new Color(0.98f, 0.96f, 1f, 1f);
            var body = FindDeep<Image>(inst, "Background_MessageBody");
            if (body != null) body.color = new Color(0.98f, 0.96f, 1f, 1f);
            var confirm = FindDeep<Transform>(inst, "Button_Confirm");
            if (confirm != null) confirm.gameObject.SetActive(false);

            var outline = GetOrAdd<Outline>(inst);
            outline.effectColor = PURPLE;
            outline.effectDistance = new Vector2(4f, -4f);
            SaveVariant(inst, AD_PREFAB);
        }

        private static void CreateBanana()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BANANA_PREFAB) != null) return;
            EnsureDir(BANANA_PREFAB);
            AssetDatabase.CopyAsset(ENEMY_SHOT, BANANA_PREFAB);

            var root = PrefabUtility.LoadPrefabContents(BANANA_PREFAB);
            root.name = "Banana";
            ((RectTransform)root.transform).sizeDelta = new Vector2(56f, 56f);
            if (root.TryGetComponent(out Image dot)) dot.enabled = false;

            var visual = NewUI("Visual", root.transform, new Vector2(56f, 56f)).AddComponent<Image>();
            visual.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BANANA_SPRITE);
            visual.preserveAspect = true;
            visual.raycastTarget = false;
            visual.gameObject.AddComponent<SpinVisual>();

            PrefabUtility.SaveAsPrefabAsset(root, BANANA_PREFAB);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CreateHey()
        {
            if (File.Exists(HEY_PREFAB)) return;

            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CIRCLE_SPRITE);
            var size = Vector2.one * 220f;
            var root = NewUI("HeyShockwave", null, size);
            var hey = root.AddComponent<HeyShockwave>();

            var area = CreateImage("Area", root.transform, size, circle, new Color(1f, 0.25f, 0.25f, 0.18f));
            var warnImage = CreateImage("Warning", root.transform, size, circle, new Color(1f, 0.35f, 0.35f, 0.6f));
            var ring = warnImage.gameObject.AddComponent<RingPulse>();
            Set(ring, "image", warnImage);
            Set(ring, "duration", 0.3f);
            warnImage.gameObject.SetActive(false);
            var wave = CreateImage("Wave", root.transform, size, circle, new Color(1f, 1f, 1f, 0.7f));
            wave.gameObject.SetActive(false);

            var bubbleSize = new Vector2(180f, 74f);
            var bubble = CreateImage("Bubble", root.transform, bubbleSize, AssetDatabase.LoadAssetAtPath<Sprite>(BUBBLE_SPRITE), Color.white);

            var label = NewUI("Text", bubble.transform, bubbleSize).AddComponent<TextMeshProUGUI>();
            label.text = "Hey!!";
            label.fontSize = 32f;
            label.fontStyle = FontStyles.Normal;
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            var font = PopupFont();
            if (font != null) label.font = font;

            Set(hey, "bubble", (RectTransform)bubble.transform);
            Set(hey, "label", label);
            Set(hey, "warningRing", ring);
            Set(hey, "warnArea", area);
            Set(hey, "wave", wave);
            SaveNew(root, HEY_PREFAB);
        }

        private static void CreateMini()
        {
            var inst = InstantiateVariantSource(ENEMY_BASE, "MiniBuddy");
            var mini = GetOrAdd<MiniBuddyEnemy>(inst);
            Set(mini, "data", AssetDatabase.LoadAssetAtPath<EnemyDataSO>(MINI_DATA));
            Set(mini, "rangeLayer", RANGE_LAYER);
            Set(mini, "_rangeOffset", new Vector2(20f, 20f));
            Set(mini, "contactRange", 36f);
            SetLook(inst, new Vector2(48f, 48f), new Color(0.9f, 0.8f, 1f, 1f));
            SaveVariant(inst, MINI_PREFAB);
        }

        private static void CreateBoss()
        {
            var inst = InstantiateVariantSource(ENEMY_BASE, "BonziBoss");
            var boss = GetOrAdd<BonziBoss>(inst);
            Set(boss, "data", AssetDatabase.LoadAssetAtPath<EnemyDataSO>(BOSS_DATA));
            Set(boss, "rangeLayer", RANGE_LAYER);
            Set(boss, "_rangeOffset", new Vector2(60f, 70f));
            SetLook(inst, new Vector2(120f, 140f), Color.white);

            var patterns = inst.transform.Find("Patterns");
            if (patterns == null)
            {
                patterns = new GameObject("Patterns", typeof(RectTransform)).transform;
                patterns.SetParent(inst.transform, false);
            }
            var go = patterns.gameObject;
            var runner = GetOrAdd<BonziPatternRunner>(go);
            Set(runner, "settings", AssetDatabase.LoadAssetAtPath<BonziPatternSettingsSO>(PATTERN_SETTINGS));
            Set(runner, "dangerSource", (int)VirusEnum.BonziBuddy);

            var ad = GetOrAdd<AdPopupPattern>(go);
            Set(ad, "popupPrefab", AssetDatabase.LoadAssetAtPath<AdPopup>(AD_PREFAB));
            Set(ad, "pose", Pose("laugh"));
            var banana = GetOrAdd<BananaPattern>(go);
            Set(banana, "bananaPrefab", AssetDatabase.LoadAssetAtPath<Projectile>(BANANA_PREFAB));
            Set(banana, "pose", Pose("cool"));
            var hey = GetOrAdd<HeyShockwavePattern>(go);
            Set(hey, "wavePrefab", AssetDatabase.LoadAssetAtPath<HeyShockwave>(HEY_PREFAB));
            Set(hey, "pose", Pose("wave"));
            var mini = GetOrAdd<MiniBuddyPattern>(go);
            Set(mini, "buddyPrefab", AssetDatabase.LoadAssetAtPath<MiniBuddyEnemy>(MINI_PREFAB));
            Set(mini, "pose", Pose("superLaugh"));

            Set(boss, "face", Find<Image>(inst, "Image"));
            Set(boss, "idlePose", Pose("idle"));
            Set(boss, "deadPose", Pose("closeEye"));

            SaveVariant(inst, BOSS_PREFAB);
        }

        private static void SetLook(GameObject inst, Vector2 size, Color color)
        {
            ((RectTransform)inst.transform).sizeDelta = size;
            var image = Find<Image>(inst, "Image");
            if (image != null)
            {
                image.rectTransform.sizeDelta = size;
                image.sprite = LoadSprite(BONZI_SPRITE);
                image.color = color;
                image.preserveAspect = true;
            }
            SetBoxCollider(inst, size * 0.8f);
        }

        #endregion

        #region Scene

        [MenuItem("SUNFISHH/Stage2/3. Setup CombatSYS2")]
        public static void SetupScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CombatSYS2")
            {
                Debug.LogWarning("[StageTwoSetup] CombatSYS2 씬을 열고 실행하세요");
                return;
            }

            var old = GameObject.Find("StageTwoInfection");
            if (old != null) Undo.DestroyObjectImmediate(old);

            if (!ConfigureBattle(null)) return;
            SetupDialog(Object.FindAnyObjectByType<StageFlow>(FindObjectsInactive.Include));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[StageTwoSetup] CombatSYS2 구성 완료");
        }

        private static void SetupDialog(StageFlow flow)
        {
            Set(flow, "startOnPlay", false);

            var sequence = Object.FindAnyObjectByType<BonziBuddySequence>(FindObjectsInactive.Include);
            if (sequence == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BONZI_CANVAS);
                if (prefab == null) return;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(inst, "Bonzi Canvas");
                sequence = inst.GetComponentInChildren<BonziBuddySequence>(true);
            }
            var canvas = sequence.GetComponentInParent<Canvas>(true).rootCanvas;

            var volume = Object.FindAnyObjectByType<Volume>(FindObjectsInactive.Include);
            if (volume == null)
            {
                var go = new GameObject("BonziBuddy Global Volume");
                Undo.RegisterCreatedObjectUndo(go, "Bonzi Volume");
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10f;
                volume.weight = 0f;
                volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RED_PROFILE);
            }
            var transition = canvas.GetComponentInChildren<BonziBuddyBattleTransition>(true);
            if (transition != null)
            {
                Set(transition, "redVolume", volume);
                Set(transition, "firstBattle", AssetDatabase.LoadAssetAtPath<EventChannelSO>(CHANNEL));
            }

            var windows = Object.FindAnyObjectByType<WindowManager>(FindObjectsInactive.Include);
            if (windows == null)
            {
                var go = new GameObject("WindowManager");
                Undo.RegisterCreatedObjectUndo(go, "Window Manager");
                windows = go.AddComponent<WindowManager>();
            }
            Set(windows, "windowParent", canvas.transform);

            var test = Object.FindAnyObjectByType<BonziDialogTest>(FindObjectsInactive.Include);
            if (test == null) test = Undo.AddComponent<BonziDialogTest>(flow.gameObject);
            Set(test, "sequence", sequence);
            Set(test, "flow", flow);
            Set(test, "channel", AssetDatabase.LoadAssetAtPath<EventChannelSO>(CHANNEL));
        }

        [MenuItem("SUNFISHH/Stage2/4. Setup GameScene")]
        public static void SetupGameScene()
        {
            var memz = Object.FindAnyObjectByType<MemezGameBattle>(FindObjectsInactive.Include);
            if (memz == null)
            {
                Debug.LogWarning("[StageTwoSetup] MemezGameBattle이 있는 씬(GameScene)을 열고 실행하세요");
                return;
            }

            var memzSo = new SerializedObject(memz);
            var memzTemplate = memzSo.FindProperty("battleTemplate").objectReferenceValue as GameObject;
            if (memzTemplate == null)
            {
                Debug.LogWarning("[StageTwoSetup] MemezGameBattle.battleTemplate 비어있음");
                return;
            }

            var battle = Object.FindAnyObjectByType<BonziGameBattle>(FindObjectsInactive.Include);
            if (battle == null) battle = Undo.AddComponent<BonziGameBattle>(memz.gameObject);

            var template = new SerializedObject(battle).FindProperty("battleTemplate").objectReferenceValue as GameObject;
            if (template == null) template = Duplicate(memzTemplate, BATTLE_TEMPLATE);
            if (template == null)
            {
                Debug.LogWarning("[StageTwoSetup] 전투 템플릿 복제 실패");
                return;
            }

            Set(battle, "desktopCanvas", memzSo.FindProperty("desktopCanvas").objectReferenceValue);
            Set(battle, "desktopScaler", memzSo.FindProperty("desktopScaler").objectReferenceValue);
            Set(battle, "desktop", memzSo.FindProperty("desktop").objectReferenceValue);
            var battleSo = new SerializedObject(battle);
            battleSo.CopyFromSerializedProperty(memzSo.FindProperty("desktopWindowRoots"));
            battleSo.ApplyModifiedProperties();
            Set(battle, "battleTemplate", template);
            Set(battle, "channel", AssetDatabase.LoadAssetAtPath<EventChannelSO>(CHANNEL));

            if (!ConfigureBattle(template)) return;

            EditorSceneManager.MarkSceneDirty(memz.gameObject.scene);
            Selection.activeGameObject = template;
            Debug.Log("[StageTwoSetup] GameScene 본지 전투 구성 완료 (씬 저장은 직접)");
        }

        private static bool ConfigureBattle(GameObject root)
        {
            var flow = FindIn<StageFlow>(root);
            if (flow == null)
            {
                Debug.LogWarning("[StageTwoSetup] StageFlow 없음");
                return false;
            }

            var settings = AssetDatabase.LoadAssetAtPath<StageSettingsSO>(STAGE_SETTINGS);
            int bonzi = (int)VirusEnum.BonziBuddy;
            Set(flow, "settings", settings);
            Set(flow, "bossPrefab", AssetDatabase.LoadAssetAtPath<BonziBoss>(BOSS_PREFAB));
            Set(flow, "dangerSource", bonzi);
            Set(flow, "startOnPlay", true);
            Set(flow, "useVirusManagerDanger", true);
            var intro = FindIn<StageIntro>(root);
            if (intro == null) intro = Undo.AddComponent<StageIntro>(flow.gameObject);
            Set(intro, "skinWindowName", VIEWER_NAME);
            Set(flow, "intro", intro);

            var objectSpawner = FindIn<BattleObjectSpawner>(root);
            if (objectSpawner != null) Set(objectSpawner, "settings", settings);

            var combat = FindIn<StageCombat>(root);
            if (combat != null) Set(combat, "stage", 2);

            var danger = FindIn<VirusDangerController>(root);
            if (danger != null) Set(danger, "dangerSource", bonzi);

            foreach (var spawner in FindAllIn<EnemySpawner>(root))
                Set(spawner, "dangerSource", bonzi);

            ApplyViewerSkin(flow, settings);
            PlaceBossSpawnPoint(flow, root);
            return true;
        }

        private static void ApplyViewerSkin(StageFlow flow, StageSettingsSO settings)
        {
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>(VIEWER_PANEL);
            if (panel == null) return;

            var list = new SerializedObject(flow).FindProperty("spawners");
            for (int i = 0; i < list.arraySize; ++i)
            {
                var slot = settings.SlotOf(i);
                var spawner = list.GetArrayElementAtIndex(i).objectReferenceValue as EnemySpawner;
                if (slot == null || slot.displayName != VIEWER_NAME || spawner == null || spawner.WindowRange == null) continue;

                var window = spawner.WindowRange.GetComponentInParent<AbstractWindow>(true);
                if (window != null) CopySkin(panel.transform, window.transform);
            }
        }

        private static void CopySkin(Transform from, Transform to)
        {
            foreach (var src in from.GetComponentsInChildren<Graphic>(true))
            {
                string path = PathOf(src.transform, from);
                var target = path.Length == 0 ? to : to.Find(path);
                if (target == null || !target.TryGetComponent(out Graphic dst) || dst.GetType() != src.GetType()) continue;

                Undo.RecordObject(dst, "3D Viewer Skin");
                dst.color = src.color;
                if (src is Image srcImage && dst is Image dstImage)
                {
                    dstImage.sprite = srcImage.sprite;
                    dstImage.type = srcImage.type;
                }
                if (src is TMP_Text srcText && dst is TMP_Text dstText) dstText.text = srcText.text;
                PrefabUtility.RecordPrefabInstancePropertyModifications(dst);
            }
        }

        private static string PathOf(Transform t, Transform root)
        {
            string path = "";
            for (; t != root; t = t.parent) path = path.Length == 0 ? t.name : t.name + "/" + path;
            return path;
        }

        private static void PlaceBossSpawnPoint(StageFlow flow, GameObject root)
        {
            var list = new SerializedObject(flow).FindProperty("spawners");
            EnemySpawner best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < list.arraySize; ++i)
            {
                var spawner = list.GetArrayElementAtIndex(i).objectReferenceValue as EnemySpawner;
                if (spawner == null || spawner.WindowRange == null) continue;
                Vector2 c = AbstractAgent.GetWorldRect(spawner.WindowRange).center;
                if (c.x - c.y <= bestScore) continue;
                bestScore = c.x - c.y;
                best = spawner;
            }
            if (best == null) return;

            var point = root == null ? EnsureBossSpawnPoint(best) : SpawnPointIn(root, best);
            Rect r = AbstractAgent.GetWorldRect(best.WindowRange);
            point.position = new Vector3(r.xMax - r.width * 0.15f, r.yMin + r.height * 0.2f, point.position.z);
            Set(flow, "bossSpawnPoint", point);
        }

        private static Transform SpawnPointIn(GameObject root, EnemySpawner spawner)
        {
            var range = spawner.WindowRange;
            Transform window = range.transform.parent != null ? range.transform.parent : range.transform;
            var point = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "BossSpawnPoint");
            if (point == null)
            {
                point = new GameObject("BossSpawnPoint", typeof(RectTransform)).transform;
                Undo.RegisterCreatedObjectUndo(point.gameObject, "BossSpawnPoint");
            }
            point.SetParent(window, false);
            return point;
        }

        private static GameObject Duplicate(GameObject source, string objName)
        {
            Selection.activeGameObject = source;
            Unsupported.DuplicateGameObjectsUsingPasteboard();
            var copy = Selection.activeGameObject;
            if (copy == null || copy == source) return null;
            copy.name = objName;
            copy.SetActive(false);
            return copy;
        }

        private static T FindIn<T>(GameObject root) where T : Component =>
            root != null ? root.GetComponentInChildren<T>(true) : Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static T[] FindAllIn<T>(GameObject root) where T : Component =>
            root != null ? root.GetComponentsInChildren<T>(true) : Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        #endregion

        #region Util

        private static Image CreateImage(string objName, Transform parent, Vector2 size, Sprite sprite, Color color)
        {
            var image = NewUI(objName, parent, size).AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_FontAsset PopupFont()
        {
            var popup = AssetDatabase.LoadAssetAtPath<GameObject>(MEMZ_POPUP);
            var text = popup != null ? popup.GetComponentInChildren<TMP_Text>(true) : null;
            return text != null ? text.font : null;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();

        private static Sprite Pose(string pose) => LoadSprite(POSE_DIR + "bonzi_" + pose + ".png");

        private static T FindDeep<T>(GameObject root, string objName) where T : Component
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(c => c.name == objName);
            return t != null ? t.GetComponent<T>() : null;
        }

        private static void FixCenter(RectTransform rt)
        {
            Vector2 size = rt.anchorMin == rt.anchorMax ? rt.sizeDelta : REF_SCREEN * (rt.anchorMax - rt.anchorMin) + rt.sizeDelta;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition3D = Vector3.zero;
        }

        private static void SaveNew(GameObject root, string path)
        {
            EnsureDir(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void SetBoxCollider(GameObject go, Vector2 size)
        {
            var poly = go.GetComponent<PolygonCollider2D>();
            if (poly == null) return;
            Vector2 h = size * 0.5f;
            poly.pathCount = 1;
            poly.SetPath(0, new[] { new Vector2(-h.x, -h.y), new Vector2(h.x, -h.y), new Vector2(h.x, h.y), new Vector2(-h.x, h.y) });
        }

        #endregion
    }
}
