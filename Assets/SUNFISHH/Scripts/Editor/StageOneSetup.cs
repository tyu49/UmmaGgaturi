using System.Collections.Generic;
using System.IO;
using System.Linq;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.Stage.Objects;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script.Virtual_OS.Virus.Viruses;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.EditorTool
{
    // 스테이지 1 MEMZ 전투용 데이터·프리팹·CombatSYS 구성 생성 (원본 에셋은 수정하지 않고 Variant 생성)
    public static class StageOneSetup
    {
        private const string ROOT = "Assets/SUNFISHH";
        private const string ART = "Assets/_UmmaGgaturi_Resourse/Prefab";
        private const string ENEMY_DIR = ROOT + "/Prefabs/Enemy";
        private const string ENEMY_BASE = ENEMY_DIR + "/Enemy.prefab";

        private const string BOSS_DATA = ROOT + "/Data/Boss/MemzBoss.asset";
        private const string PATTERN_SETTINGS = ROOT + "/Data/Boss/MemzPatternSettings.asset";
        private const string STAGE_SETTINGS = ROOT + "/Data/Stage/StageOneSettings.asset";
        private const string FOLDER_DATA = ROOT + "/Data/Stage/FolderData.asset";

        private const string BOSS_PREFAB = ROOT + "/Prefabs/Enemy/Boss/MemzBoss.prefab";
        private const string POPUP_PREFAB = ROOT + "/Prefabs/Boss/ErrorPopup.prefab";
        private const string CAT_PREFAB = ROOT + "/Prefabs/Boss/NyanCat.prefab";
        private const string ZONE_PREFAB = ROOT + "/Prefabs/Boss/InfectionZone.prefab";
        private const string FOLDER_PREFAB = ROOT + "/Prefabs/Stage/Folder.prefab";
        private const string TRASH_PREFAB = ROOT + "/Prefabs/Stage/TrashCan.prefab";
        private const string ART_UI = "Assets/Latte_Lover/LHS_PackageImport/04. Textures/UI Resource/";

        private const string ART_POPUP = ART + "/NyanCat/Nyancat_Panel_SystemError.prefab";
        private const string ART_CAT = ART + "/NyanCat/NyanCat.prefab";
        private const string ART_ZONE_FX = ART + "/NyanCat/Nyancat_GlitchZoneFX.prefab";
        private const string ART_HIT = ART + "/HitEffect.prefab";
        private const string MEMEZ_BATTLE = "Assets/TYU/DataBase/Virus/MEMEZ/MemezBattle.prefab";
        private const string CIRCLE_SPRITE = "Assets/Latte_Lover/LHS_PackageImport/04. Textures/CIrcle1.png";
        private const string PIXELIZE_MAT_GUID = "ac59c5e12e0590e49845be9aae7678d5";
        private const string OVERLAY_SHADER = ROOT + "/Shader/EffectOverlay.shader";

        private const int RANGE_LAYER = 1 << 10;
        private static readonly Vector2 REF_SCREEN = new(1920f, 1080f);

        // Phase 5
        private const string WEAPON_DIR = ROOT + "/Prefabs/Player/Weapon";
        private const string PLAYER_PREFAB = ROOT + "/Prefabs/Player/Player.prefab";
        private const string ENEMY_SHOT = ENEMY_DIR + "/EnemyShot.prefab";
        private const string WINDOW_DIR = ROOT + "/Prefabs/Window";
        private const string UMMA_PREFAB = WINDOW_DIR + "/Umma.prefab";
        private const string BATTLE_UI = ART + "/UI/Battle/Edited";
        private const string FX_PLAYER = ART + "/Player/";
        private const string FX_ENEMY = ART + "/Enemy/";
        private const string WEAPON_ICON = "Assets/Latte_Lover/LHS_PackageImport/01. Prefabs/_Test/Test/CombatFX/Icons/";

        // place: 씬에 배치할 창 (순서 = 플레이어 _moveRange·StageSettings.Windows 순서, 첫 번째가 시작 창). 1920x1080 기준, 안 겹치게
        private static readonly (string source, string name, Vector2 pos, bool place, string displayName, VaccineType weakness)[] BATTLE_WINDOWS =
        {
            (BATTLE_UI + "/Panel_Calculator_Edited.prefab", "Battle_Calculator", new Vector2(290f, -262f), true, "계산기", VaccineType.Firewall),
            (BATTLE_UI + "/Panel_Paint_Edited.prefab", "Battle_Paint", new Vector2(-545f, -95f), true, "그림판", VaccineType.Patch),
            (BATTLE_UI + "/Panel_Minesweeper_Edited.prefab", "Battle_Minesweeper", new Vector2(737f, -215f), true, "지뢰찾기", VaccineType.Scanner),
            (BATTLE_UI + "/BattlePanel Variant.prefab", "Battle_Panel", new Vector2(182f, 255f), true, "Noblox", VaccineType.Clone),
        };

        private const string BOSS_WINDOW = "Battle_Paint"; // 가장 큰 창
        private const string UNKNOWN_SHOT = ENEMY_DIR + "/EnemyShot_Unknown.prefab";

        private static readonly string[] OLD_WINDOWS = { "Umma", "Appa", "Halmoney", "HalAppa" };

        private static readonly string[] PHASE5_FX =
        {
            FX_PLAYER + "FX_Player_BeamBody.prefab", FX_PLAYER + "FX_Player_BeamTip.prefab",
            FX_PLAYER + "FX_Player_Clone.prefab", FX_PLAYER + "FX_Player_CloneShot.prefab", FX_PLAYER + "FX_Player_FirewallTile.prefab",
            FX_ENEMY + "Enemy01_Charge.prefab", FX_ENEMY + "FX_Enemy01_DashTrail.prefab", FX_ENEMY + "FX_Enemy01_Collision.prefab",
            FX_ENEMY + "FX_Enemy02_Projectile.prefab", FX_ENEMY + "FX_Enemy02_ProjectileHit.prefab",
            FX_ENEMY + "FX_Enemy03_SlowWave.prefab", FX_ENEMY + "FX_Enemy04_HealingAura.prefab",
            FX_ENEMY + "FX_Enemy05_ChargeWarning.prefab", FX_ENEMY + "FX_Enemy05_DashTrail.prefab", FX_ENEMY + "FX_Enemy05_Collision.prefab",
            FX_ENEMY + "FX_Enemy06_RepelWave.prefab", FX_ENEMY + "FX_Enemy07_Shield.prefab",
            FX_ENEMY + "FX_Enemy08_ExplosionWarning.prefab", FX_ENEMY + "FX_Enemy08_Explosion.prefab",
        };

        [MenuItem("SUNFISHH/Stage1/All (Data + Prefabs + Scene)")]
        public static void All()
        {
            CreateData();
            CreatePrefabs();
            CreateArtPrefabs();
            SetupScene();
        }

        #region Data

        [MenuItem("SUNFISHH/Stage1/1. Create Data")]
        public static void CreateData()
        {
            var boss = LoadOrCreate<EnemyDataSO>(BOSS_DATA);
            SetData(boss, "MEMZ", 500, 60f, 15, 1f, 0f);
            Set(boss, B("DetectRange"), 3000f);
            Set(boss, B("AttackRange"), 60f);
            Set(boss, B("DeadDestroyDelay"), 1f);
            Set(boss, B("Xp"), 0);

            var folder = LoadOrCreate<EnemyDataSO>(FOLDER_DATA);
            SetData(folder, "Folder", 30, 0f, 0, 999f, 0f);
            Set(folder, B("DetectRange"), 0f);
            Set(folder, B("AttackRange"), 0f);
            Set(folder, B("DeadDestroyDelay"), 0.5f);
            Set(folder, B("Xp"), 0);

            SetPatternValues(LoadOrCreate<MemezPatternSettingsSO>(PATTERN_SETTINGS));

            var stage = LoadOrCreate<StageSettingsSO>(STAGE_SETTINGS);
            var so = new SerializedObject(stage);
            // 약점별로 창에 나뉨 (EnemyDataSO.Weakness 기준)
            FillEntries(so.FindProperty(B("Monsters")),
                ("SecurityError", 1f, 6), ("VulnerabilityError", 1f, 6),
                ("WarningError", 1f, 3), ("UnknownError", 0.7f, 3), ("BlockError", 0.8f, 3), ("RecoveryError", 0.6f, 3),
                ("OverloadError", 0.7f, 3), ("RepelError", 0.8f, 3), ("LockError", 0.5f, 3), ("RunawayError", 1f, 3));
            var slots = so.FindProperty(B("Windows"));
            var placed = BATTLE_WINDOWS.Where(w => w.place).ToArray();
            slots.arraySize = placed.Length;
            for (int i = 0; i < placed.Length; ++i)
            {
                var slot = slots.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("displayName").stringValue = placed[i].displayName;
                slot.FindPropertyRelative("weakness").enumValueIndex = (int)placed[i].weakness;
            }
            so.FindProperty(B("StartTitle")).stringValue = "FINAL WAVE - MEMZ";
            so.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            Debug.Log("[StageOneSetup] 데이터 생성 완료");
        }

        // 프로토타입 기준 수치
        private static void SetPatternValues(MemezPatternSettingsSO settings)
        {
            Set(settings, B("TeleportInterval"), 10f);
            Set(settings, B("ErrorCooldown"), 4f);
            Set(settings, B("ErrorCount"), Vector2Int.one);
            Set(settings, B("ErrorHighCount"), new Vector2Int(1, 2));
            Set(settings, B("ErrorMaxActive"), 6);
            Set(settings, B("ZoneCooldown"), 6f);
            Set(settings, B("ZoneFxScale"), 0.66f);
            Set(settings, B("GlitchCooldown"), 8f);
            Set(settings, B("GlitchInvertTime"), 2f);
            Set(settings, B("GlitchCount"), 1);
            Set(settings, B("SummonCooldown"), 2.5f);
        }

        private static void SetData(EnemyDataSO data, string enemyName, int hp, float speed, int damage, float coolTime, float knockback)
        {
            Set(data, B("EnemyName"), enemyName);
            Set(data, B("DisplayName"), enemyName);
            Set(data, B("MaxHp"), hp);
            Set(data, B("MoveSpeed"), speed);
            Set(data, B("AttackDamage"), damage);
            Set(data, B("AttackCoolTime"), coolTime);
            Set(data, B("KnockbackDistance"), knockback);
            Set(data, B("HitStunTime"), 0f);
            Set(data, B("CanProliferate"), false);
        }

        private static void FillEntries(SerializedProperty array, params (string prefab, float weight, int prewarm)[] entries)
        {
            array.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; ++i)
            {
                var e = array.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("prefab").objectReferenceValue = LoadEnemy($"{ENEMY_DIR}/{entries[i].prefab}.prefab");
                e.FindPropertyRelative("weight").floatValue = entries[i].weight;
                e.FindPropertyRelative("prewarm").intValue = entries[i].prewarm;
            }
        }

        #endregion

        #region Prefabs

        [MenuItem("SUNFISHH/Stage1/2. Create Prefabs")]
        public static void CreatePrefabs()
        {
            AddHitEffectToEnemyBase();
            CreatePopup();
            CreateCat();
            CreateZone();
            CreateBoss();
            CreateFolder();
            CreateTrash();
            EditPrefab(PLAYER_PREFAB, root => GetOrAdd<WindowCursor>(root));
            AssetDatabase.SaveAssets();
            Debug.Log("[StageOneSetup] 프리팹 생성 완료");
        }

        [MenuItem("SUNFISHH/Stage1/4. Phase5 Art (Windows + FX Prefabs)")]
        public static void CreateArtPrefabs()
        {
            foreach (var w in BATTLE_WINDOWS) CreateBattleWindow(w.source, w.name);
            CreateWeaponFx();
            CreateEnemyFx();
            ApplyWeaponIcons();
            AssetDatabase.SaveAssets();
            Debug.Log("[StageOneSetup] Phase5 프리팹 완료");
        }

        [MenuItem("SUNFISHH/Stage1/5. Weapon Icons")]
        public static void ApplyWeaponIcons()
        {
            SetIcon("Upgrade_CloneCount", "Icon_Clone");
            SetIcon("Upgrade_CloneHp", "Icon_Clone");
            SetIcon("Upgrade_FirewallCount", "Icon_Firewall");
            SetIcon("Upgrade_FirewallDuration", "Icon_Firewall");
            AssetDatabase.SaveAssets();
        }

        private static void SetIcon(string upgrade, string icon)
        {
            var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{ROOT}/Data/Upgrade/{upgrade}.asset");
            var sprite = AssetDatabase.LoadAllAssetsAtPath(WEAPON_ICON + icon + ".aseprite").OfType<Sprite>().FirstOrDefault();
            if (data == null || sprite == null) { Debug.LogWarning($"[StageOneSetup] 아이콘 실패: {upgrade}"); return; }
            Set(data, B("Icon"), sprite);
            EditorUtility.SetDirty(data);
        }

        // 공통 피격 FX: SUNFISHH Enemy.prefab의 HitFeedback에 추가 (모든 몬스터·보스·폴더에 적용)
        private static void AddHitEffectToEnemyBase()
        {
            var root = PrefabUtility.LoadPrefabContents(ENEMY_BASE);
            var hit = root.transform.Find("HitFeedback");
            if (hit != null && hit.GetComponent<EffectSpawnFeedback>() == null)
            {
                var fx = hit.gameObject.AddComponent<EffectSpawnFeedback>();
                Set(fx, "prefab", LoadFx(ART_HIT));
                Set(fx, "faceTarget", false);
                PrefabUtility.SaveAsPrefabAsset(root, ENEMY_BASE);
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CreatePopup()
        {
            var inst = InstantiateVariantSource(ART_POPUP, "ErrorPopup");
            // 원본은 화면 전체 stretch(1920x1080 기준 -1400,-878) → 가운데 기준 520x202
            FixCenter((RectTransform)inst.transform);
            var popup = GetOrAdd<ErrorPopup>(inst);
            var title = Find<TMP_Text>(inst, "Background_TitleBar/Text_Title");
            var message = Find<TMP_Text>(inst, "Text_Message");
            Set(popup, "closeButton", Find<Button>(inst, "Background_TitleBar/Button_Close"));
            Set(popup, "confirmButton", Find<Button>(inst, "Button_Confirm"));
            Set(popup, "titleText", title);
            Set(popup, "messageText", message);
            if (title != null) title.text = "시스템 오류";
            if (message != null) message.text = "알 수 없는 오류가 발생했습니다.";
            SaveVariant(inst, POPUP_PREFAB);
        }

        private static void CreateCat()
        {
            var inst = InstantiateVariantSource(ART_CAT, "NyanCat");
            GetOrAdd<NyanCatRunner>(inst);
            SaveVariant(inst, CAT_PREFAB);
        }

        private static void CreateZone()
        {
            if (File.Exists(ZONE_PREFAB)) return;

            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CIRCLE_SPRITE);
            var root = NewUI("InfectionZone", null, Vector2.one * 140f);
            var zone = root.AddComponent<InfectionZone>();

            var area = NewUI("Area", root.transform, Vector2.one * 140f).AddComponent<Image>();
            area.sprite = circle;
            area.raycastTarget = false;
            area.color = new Color(0.6f, 0.1f, 0.9f, 0f);

            var warnObj = NewUI("Warning", root.transform, Vector2.one * 140f);
            var warnImage = warnObj.AddComponent<Image>();
            warnImage.sprite = circle;
            warnImage.raycastTarget = false;
            warnImage.color = new Color(0.85f, 0.35f, 1f, 0.6f);
            var ring = warnObj.AddComponent<RingPulse>();
            Set(ring, "image", warnImage);
            Set(ring, "duration", 0.35f);
            warnObj.SetActive(false);

            Set(zone, "warningRing", ring);
            Set(zone, "area", area);
            SaveNew(root, ZONE_PREFAB);
        }

        private static void CreateBoss()
        {
            var inst = InstantiateVariantSource(ENEMY_BASE, "MemzBoss");
            var boss = GetOrAdd<MemezBoss>(inst);
            Set(boss, "data", AssetDatabase.LoadAssetAtPath<EnemyDataSO>(BOSS_DATA));
            Set(boss, "rangeLayer", RANGE_LAYER);
            Set(boss, "_rangeOffset", new Vector2(70f, 50f));

            // 외형: MemezBattle의 MEMZ 참고
            var size = new Vector2(140f, 98f);
            ((RectTransform)inst.transform).sizeDelta = size;
            var image = Find<Image>(inst, "Image");
            var source = LoadMemzImage();
            if (image != null)
            {
                image.rectTransform.sizeDelta = size;
                if (source != null)
                {
                    image.sprite = source.sprite;
                    image.color = source.color;
                }
                image.preserveAspect = true;
            }
            SetBoxCollider(inst, size * 0.8f);

            var patterns = inst.transform.Find("Patterns");
            if (patterns == null)
            {
                patterns = new GameObject("Patterns", typeof(RectTransform)).transform;
                patterns.SetParent(inst.transform, false);
            }
            Set(GetOrAdd<UIFxVisual>(inst), "prefab", AssetDatabase.LoadAssetAtPath<GameObject>(ART_CAT));
            var runner = GetOrAdd<MemezPatternRunner>(patterns.gameObject);
            Set(runner, "settings", AssetDatabase.LoadAssetAtPath<MemezPatternSettingsSO>(PATTERN_SETTINGS));
            Set(runner, "teleportLabel", CreateBossLabel(inst, size));

            // 해금 페이즈 (HP 100~75% = 1, ~50% = 2, ~25% = 3, 이하 = 4)
            var summon = GetOrAdd<SummonPattern>(patterns.gameObject);
            Set(summon, "minPhase", 1);
            var zonePattern = GetOrAdd<InfectionZonePattern>(patterns.gameObject);
            Set(zonePattern, "zonePrefab", AssetDatabase.LoadAssetAtPath<InfectionZone>(ZONE_PREFAB));
            Set(zonePattern, "zoneFx", LoadFx(ART_ZONE_FX));
            Set(zonePattern, "minPhase", 2);
            var cat = GetOrAdd<NyanCatPattern>(patterns.gameObject);
            Set(cat, "catPrefab", AssetDatabase.LoadAssetAtPath<NyanCatRunner>(CAT_PREFAB));
            Set(cat, "minPhase", 2);
            var error = GetOrAdd<ErrorWindowPattern>(patterns.gameObject);
            Set(error, "popupPrefab", AssetDatabase.LoadAssetAtPath<ErrorPopup>(POPUP_PREFAB));
            Set(error, "minPhase", 3);
            Set(GetOrAdd<ScreenGlitchPattern>(patterns.gameObject), "minPhase", 4);
            Set(GetOrAdd<WindowDriftPattern>(patterns.gameObject), "minPhase", 4);

            SaveVariant(inst, BOSS_PREFAB);
        }

        // 보스 머리 위 "N초 후 이동" (폰트는 오류 팝업 것)
        private static TMP_Text CreateBossLabel(GameObject boss, Vector2 bossSize)
        {
            var existing = boss.transform.Find("TeleportLabel");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var label = NewUI("TeleportLabel", boss.transform, new Vector2(200f, 30f)).AddComponent<TextMeshProUGUI>();
            ((RectTransform)label.transform).anchoredPosition = new Vector2(0f, bossSize.y * 0.5f + 18f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 18f;
            label.color = new Color(1f, 0.35f, 0.35f, 1f);
            label.raycastTarget = false;
            label.text = "10초 후 이동";

            var popup = AssetDatabase.LoadAssetAtPath<GameObject>(POPUP_PREFAB);
            var font = popup != null ? popup.GetComponentInChildren<TMP_Text>(true) : null;
            if (font != null) label.font = font.font;
            return label;
        }

        private static void CreateFolder()
        {
            var inst = InstantiateVariantSource(ENEMY_BASE, "Folder");
            var folder = GetOrAdd<FolderObstacle>(inst);
            Set(folder, "data", AssetDatabase.LoadAssetAtPath<EnemyDataSO>(FOLDER_DATA));
            Set(folder, "rangeLayer", RANGE_LAYER);
            Set(folder, "_rangeOffset", new Vector2(20f, 20f));

            var size = new Vector2(40f, 40f);
            ((RectTransform)inst.transform).sizeDelta = size;
            var image = Find<Image>(inst, "Image");
            if (image != null)
            {
                image.rectTransform.sizeDelta = size;
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ART_UI + "Layer 9.png");
                image.preserveAspect = true;
                image.color = Color.white;
            }
            SetBoxCollider(inst, size);
            inst.GetComponent<BlockingArea>().Size = size;
            SaveVariant(inst, FOLDER_PREFAB);
        }

        private static void CreateTrash()
        {
            if (File.Exists(TRASH_PREFAB)) return;

            var size = new Vector2(56f, 56f);
            var root = NewUI("TrashCan", null, size);
            var image = root.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ART_UI + "Layer 20.png");
            image.preserveAspect = true;
            image.raycastTarget = false;
            var cover = root.AddComponent<TrashCanCover>();
            cover.GetComponent<BlockingArea>().Size = size;
            SaveNew(root, TRASH_PREFAB);
        }

        #endregion

        #region Phase5 Prefabs

        // 아트 전투창 Variant + Umma와 같은 EnemySpawner/Range
        private static void CreateBattleWindow(string source, string windowName)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(source) == null)
            {
                Debug.LogWarning($"[StageOneSetup] 창 원본 없음: {source}");
                return;
            }

            var inst = InstantiateVariantSource(source, windowName);
            FixCenter((RectTransform)inst.transform);
            var range = EnsureRange(inst);

            var spawner = inst.GetComponentInChildren<EnemySpawner>(true);
            if (spawner == null)
            {
                var go = new GameObject("EnemySpawner");
                go.transform.SetParent(inst.transform, false);
                spawner = go.AddComponent<EnemySpawner>();
                var umma = AssetDatabase.LoadAssetAtPath<GameObject>(UMMA_PREFAB);
                var ummaSpawner = umma != null ? umma.GetComponentInChildren<EnemySpawner>(true) : null;
                if (ummaSpawner != null && UnityEditorInternal.ComponentUtility.CopyComponent(ummaSpawner))
                    UnityEditorInternal.ComponentUtility.PasteComponentValues(spawner);
            }
            Set(spawner, "windowRange", range);
            Set(spawner, "spawnParent", inst.transform);
            Set(spawner, "target", null);

            if (inst.GetComponent<AbstractWindow>() == null)
                Debug.LogWarning($"[StageOneSetup] {windowName}: AbstractWindow 계열 스크립트 없음 (드래그/최대화 안 됨)");
            SaveVariant(inst, $"{WINDOW_DIR}/{windowName}.prefab");
        }

        // Range 레이어 BoxCollider2D: 있으면 사용, 없으면 제목줄 아래 영역으로 생성
        private static BoxCollider2D EnsureRange(GameObject inst)
        {
            foreach (var col in inst.GetComponentsInChildren<BoxCollider2D>(true))
                if (col.gameObject.layer == 10) return col;

            var go = new GameObject("Range") { layer = 10 };
            go.transform.SetParent(inst.transform, false);
            var box = go.AddComponent<BoxCollider2D>();

            Rect r = ((RectTransform)inst.transform).rect;
            float top = r.yMax;
            if (inst.transform.Find("Background_TitleBar") is RectTransform title)
            {
                var corners = new Vector3[4];
                title.GetWorldCorners(corners);
                top = Mathf.Min(top, inst.transform.InverseTransformPoint(corners[0]).y);
            }

            const float pad = 6f;
            var content = Rect.MinMaxRect(r.xMin + pad, r.yMin + pad, r.xMax - pad, top - pad);
            box.offset = content.center;
            box.size = content.size;
            return box;
        }

        private static void CreateWeaponFx()
        {
            EditPrefab(WEAPON_DIR + "/BeamWeapon.prefab", root =>
            {
                var beam = root.GetComponent<BeamWeapon>();
                Set(beam, "_bodyFx", LoadFx(FX_PLAYER + "FX_Player_BeamBody.prefab"));
                Set(beam, "_tipFx", LoadFx(FX_PLAYER + "FX_Player_BeamTip.prefab"));
            });
            EditPrefab(WEAPON_DIR + "/Spawn/Clone.prefab", root =>
                Set(GetOrAdd<FollowFx>(root), "prefab", LoadFx(FX_PLAYER + "FX_Player_Clone.prefab")));
            EditPrefab(WEAPON_DIR + "/Spawn/CloneShot.prefab", root =>
            {
                var fx = GetOrAdd<FollowFx>(root);
                Set(fx, "prefab", LoadFx(FX_PLAYER + "FX_Player_CloneShot.prefab"));
                Set(fx, "alignToMove", true);
            });
            EditPrefab(WEAPON_DIR + "/Spawn/FirewallWall.prefab", root =>
                Set(GetOrAdd<LineTileFx>(root), "tilePrefab", LoadFx(FX_PLAYER + "FX_Player_FirewallTile.prefab")));
            EditPrefab(PLAYER_PREFAB, root =>
                Set(GetOrAdd<DashAfterImageFx>(root), "source", Find<Image>(root, "Image")));
        }

        private static void CreateEnemyFx()
        {
            // 미확인 오류 탄: EnemyShot Variant
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ENEMY_SHOT) != null)
            {
                var shot = InstantiateVariantSource(ENEMY_SHOT, "EnemyShot_Unknown");
                var fx = GetOrAdd<FollowFx>(shot);
                Set(fx, "prefab", LoadFx(FX_ENEMY + "FX_Enemy02_Projectile.prefab"));
                Set(fx, "scale", 0.4f);
                Set(fx, "alignToMove", true);
                Set(fx, "endPrefab", LoadFx(FX_ENEMY + "FX_Enemy02_ProjectileHit.prefab"));
                Set(fx, "endScale", 0.4f);
                SaveVariant(shot, UNKNOWN_SHOT);
                EditPrefab(ENEMY_DIR + "/UnknownError.prefab", root =>
                    Set(root.GetComponent<UnknownErrorEnemy>(), "shotPrefab", AssetDatabase.LoadAssetAtPath<Projectile>(UNKNOWN_SHOT)));
            }

            // 보호막(잠금 오류)은 받은 몬스터 쪽에 표시 → 공통 Enemy에
            EditPrefab(ENEMY_BASE, root =>
                Set(GetOrAdd<EnemyStateFx>(root), "statusFx", LoadFx(FX_ENEMY + "FX_Enemy07_Shield.prefab")));

            EditDashFx("WarningError", "Enemy01_Charge", "FX_Enemy01_DashTrail", "FX_Enemy01_Collision");
            EditDashFx("OverloadError", "FX_Enemy05_ChargeWarning", "FX_Enemy05_DashTrail", "FX_Enemy05_Collision");
            EditWaveFx("BlockError", "FX_Enemy03_SlowWave");
            EditWaveFx("RepelError", "FX_Enemy06_RepelWave");

            EditEnemyFx("RecoveryError", (enemy, fx) =>
            {
                Set(fx, "aliveFx", LoadFx(FX_ENEMY + "FX_Enemy04_HealingAura.prefab"));
                Set(fx, "aliveScale", ReadFloat(enemy, "supportRadius", 150f) * 2f / 270f); // 오라 지름 약 2.7유닛
            });
            EditEnemyFx("RunawayError", (enemy, fx) =>
            {
                Set(fx, "windup", ReadFloat(enemy, "fuseTime", 1.5f));
                Set(fx, "windupFx", LoadFx(FX_ENEMY + "FX_Enemy08_ExplosionWarning.prefab"));
                Set(fx, "explodeFx", LoadFx(FX_ENEMY + "FX_Enemy08_Explosion.prefab"));
                Set(fx, "explodeScale", ReadFloat(enemy, "explodeRadius", 120f) * 2f / 587f); // 폭발 지름 약 5.9유닛
            });
        }

        private static void EditDashFx(string enemyName, string charge, string trail, string collision)
        {
            EditEnemyFx(enemyName, (enemy, fx) =>
            {
                Set(fx, "windup", ReadFloat(enemy, "dashWindup", 0.3f));
                Set(fx, "windupFx", LoadFx(FX_ENEMY + charge + ".prefab"));
                Set(fx, "windupScale", 0.5f);
                Set(fx, "actionFx", LoadFx(FX_ENEMY + trail + ".prefab"));
                Set(fx, "actionFollow", true);
                Set(fx, "actionFaceTarget", true);
                Set(fx, "hitFx", LoadFx(FX_ENEMY + collision + ".prefab"));
                Set(fx, "hitScale", 0.5f);
            });
        }

        // 파동 지름(약 4.2유닛)을 공격 범위(AttackRange * 1.1)에 맞춤
        private static void EditWaveFx(string enemyName, string wave)
        {
            EditEnemyFx(enemyName, (enemy, fx) =>
            {
                float range = (enemy.Data != null ? enemy.Data.AttackRange : 60f) * 1.1f;
                Set(fx, "windup", ReadFloat(enemy, "waveWindup", 0.5f));
                Set(fx, "actionFx", LoadFx(FX_ENEMY + wave + ".prefab"));
                Set(fx, "actionFollow", false);
                Set(fx, "actionScale", range * 2f / 420f);
            });
        }

        private static void EditEnemyFx(string enemyName, global::System.Action<AbstractEnemy, EnemyStateFx> edit)
        {
            EditPrefab($"{ENEMY_DIR}/{enemyName}.prefab", root =>
            {
                var enemy = root.GetComponent<AbstractEnemy>();
                if (enemy != null) edit(enemy, GetOrAdd<EnemyStateFx>(root));
            });
        }

        private static float ReadFloat(Object target, string prop, float fallback)
        {
            var p = new SerializedObject(target).FindProperty(prop);
            return p != null && p.propertyType == SerializedPropertyType.Float ? p.floatValue : fallback;
        }

        #endregion

        #region Scene

        [MenuItem("SUNFISHH/Stage1/3. Setup CombatSYS")]
        public static void SetupScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "CombatSYS")
            {
                Debug.LogWarning("[StageOneSetup] CombatSYS 씬을 열고 실행하세요");
                return;
            }

            var effectManager = FindOrCreate<EffectManager>("EffectManager");
            Set(effectManager, "PixelizeMat", AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(PIXELIZE_MAT_GUID)));

            var pool = FindOrCreate<EffectPoolManager>("EffectPoolManager");
            Set(pool, "defaultCapacity", 5);
            Set(pool, "maxSize", 50);
            AddPrewarm(pool, ART_HIT, ART_ZONE_FX);
            AddPrewarm(pool, PHASE5_FX);

            var fxCamera = FindOrCreate<UIEffectCamera>("UIEffectCamera");
            Set(fxCamera, "overlayShader", AssetDatabase.LoadAssetAtPath<Shader>(OVERLAY_SHADER));

            var objectSpawner = FindOrCreate<BattleObjectSpawner>("BattleObjectSpawner");
            var stageSettings = AssetDatabase.LoadAssetAtPath<StageSettingsSO>(STAGE_SETTINGS);
            Set(objectSpawner, "settings", stageSettings);
            Set(objectSpawner, "folderPrefab", AssetDatabase.LoadAssetAtPath<FolderObstacle>(FOLDER_PREFAB));
            Set(objectSpawner, "trashPrefab", AssetDatabase.LoadAssetAtPath<TrashCanCover>(TRASH_PREFAB));

            var flow = FindOrCreate<StageFlow>("StageFlow");
            flow.gameObject.name = "StageFlow";
            Set(flow, "settings", stageSettings);
            Set(flow, "bossPrefab", AssetDatabase.LoadAssetAtPath<MemezBoss>(BOSS_PREFAB));
            Set(flow, "objectSpawner", objectSpawner);
            Set(flow, "stageCombat", Object.FindAnyObjectByType<StageCombat>());
            Set(flow, "notice", Object.FindAnyObjectByType<SUNFISHH.Scripts.UI.UpgradeNotice>(FindObjectsInactive.Include));

            var spawners = SetupBattleWindows();
            SetList(flow, "spawners", spawners);
            var player = Object.FindAnyObjectByType<PlayerAgent>(FindObjectsInactive.Include);
            if (player != null && spawners.Count > 0) SetList(player, "_moveRange", spawners.Select(s => s.WindowRange).ToList());
            var bossSpawner = spawners.FirstOrDefault(s => HasAncestor(s.transform, BOSS_WINDOW));
            Set(flow, "bossSpawnPoint", EnsureBossSpawnPoint(bossSpawner));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[StageOneSetup] CombatSYS 구성 완료");
        }

        // 전투창 Variant를 CombatWindows에 배치하고 기존 테스트 창은 끔 (삭제 X)
        private static List<EnemySpawner> SetupBattleWindows()
        {
            var spawners = new List<EnemySpawner>();
            var parent = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "CombatWindows");
            if (parent == null)
            {
                Debug.LogWarning("[StageOneSetup] CombatWindows 없음: 전투창 배치 생략");
                return spawners;
            }

            foreach (var (_, windowName, pos, place, _, _) in BATTLE_WINDOWS)
            {
                if (!place) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{WINDOW_DIR}/{windowName}.prefab");
                if (prefab == null) continue;

                var found = parent.Find(windowName);
                var go = found != null ? found.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                if (found == null) Undo.RegisterCreatedObjectUndo(go, windowName);
                go.name = windowName;
                go.SetActive(true);
                ((RectTransform)go.transform).anchoredPosition3D = pos; // 원본 Z(-3102 등) 제거: Overlay에서 잘림

                var spawner = go.GetComponentInChildren<EnemySpawner>(true);
                if (spawner != null && spawner.WindowRange != null) spawners.Add(spawner);
            }

            if (spawners.Count == 0) return spawners;
            foreach (var old in OLD_WINDOWS)
            {
                var t = parent.Find(old);
                if (t != null) t.gameObject.SetActive(false);
            }
            return spawners;
        }

        // 보스 창(지정 스포너, 없으면 첫 번째 활성 스포너의 창) 가운데
        public static Transform EnsureBossSpawnPoint(EnemySpawner preferred = null)
        {
            var existing = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "BossSpawnPoint");

            var spawner = preferred != null ? preferred : Object.FindObjectsByType<EnemySpawner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(s => s.WindowRange != null);
            if (spawner == null || spawner.WindowRange == null) return existing;

            var range = spawner.WindowRange;
            Transform window = range.transform.parent != null ? range.transform.parent : range.transform;
            if (existing == null)
            {
                existing = new GameObject("BossSpawnPoint", typeof(RectTransform)).transform;
                Undo.RegisterCreatedObjectUndo(existing.gameObject, "BossSpawnPoint");
            }
            existing.SetParent(window, false);
            existing.position = AbstractAgent.GetWorldRect(range).center;
            return existing;
        }

        public static void AddPrewarm(EffectPoolManager pool, params string[] paths)
        {
            var so = new SerializedObject(pool);
            var list = so.FindProperty("prewarmEffects");
            foreach (var path in paths)
            {
                var fx = LoadFx(path);
                if (fx == null) continue;
                bool has = false;
                for (int i = 0; i < list.arraySize; ++i)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == fx) has = true;
                if (has) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fx;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion

        #region Util

        public static string B(string property) => $"<{property}>k__BackingField";

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureDir(path);
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureDir(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;
            EnsureDir(dir);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(dir)?.Replace('\\', '/'), Path.GetFileName(dir));
        }

        public static void Set(Object target, string prop, object value)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(prop);
            if (p == null)
            {
                Debug.LogWarning($"[StageOneSetup] {target.name}.{prop} 없음");
                return;
            }

            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case null: p.objectReferenceValue = null; break;
                case int i when p.propertyType == SerializedPropertyType.LayerMask: p.intValue = i; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector2 v: p.vector2Value = v; break;
                case Vector2Int v: p.vector2IntValue = v; break;
                case Color c: p.colorValue = c; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static EffectPlayer LoadFx(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<EffectPlayer>() : null;
        }

        private static AbstractEnemy LoadEnemy(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<AbstractEnemy>() : null;
        }

        private static Image LoadMemzImage()
        {
            var battle = AssetDatabase.LoadAssetAtPath<GameObject>(MEMEZ_BATTLE);
            if (battle == null) return null;
            var memz = battle.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MEMZ");
            return memz != null ? memz.GetComponent<Image>() : null;
        }

        public static GameObject InstantiateVariantSource(string sourcePath, string variantName)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            inst.name = variantName;
            return inst;
        }

        private static bool HasAncestor(Transform t, string ancestorName)
        {
            for (; t != null; t = t.parent)
                if (t.name == ancestorName) return true;
            return false;
        }

        // stretch 앵커면 REF_SCREEN 기준 크기로 바꿔 가운데 기준 고정 크기로
        private static void FixCenter(RectTransform rt)
        {
            Vector2 size = rt.anchorMin == rt.anchorMax ? rt.sizeDelta : REF_SCREEN * (rt.anchorMax - rt.anchorMin) + rt.sizeDelta;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition3D = Vector3.zero;
        }

        private static void EditPrefab(string path, global::System.Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning($"[StageOneSetup] 프리팹 없음: {path}");
                return;
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void SetList<T>(Object target, string prop, List<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(prop);
            if (p == null || !p.isArray) return;
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; ++i) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SaveVariant(GameObject inst, string path)
        {
            EnsureDir(path);
            PrefabUtility.SaveAsPrefabAsset(inst, path);
            Object.DestroyImmediate(inst);
        }

        private static void SaveNew(GameObject root, string path)
        {
            EnsureDir(path);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        public static GameObject NewUI(string objName, Transform parent, Vector2 size)
        {
            var go = new GameObject(objName, typeof(RectTransform)) { layer = 5 };
            if (parent != null) go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = size;
            return go;
        }

        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
        }

        public static T Find<T>(GameObject root, string path) where T : Component
        {
            var t = root.transform.Find(path);
            return t != null ? t.GetComponent<T>() : null;
        }

        private static void SetBoxCollider(GameObject go, Vector2 size)
        {
            var poly = go.GetComponent<PolygonCollider2D>();
            if (poly == null) return;
            Vector2 h = size * 0.5f;
            poly.pathCount = 1;
            poly.SetPath(0, new[] { new Vector2(-h.x, -h.y), new Vector2(h.x, -h.y), new Vector2(h.x, h.y), new Vector2(-h.x, h.y) });
        }

        private static T FindOrCreate<T>(string objName) where T : Component
        {
            var found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (found != null) return found;
            var go = new GameObject(objName);
            Undo.RegisterCreatedObjectUndo(go, objName);
            return go.AddComponent<T>();
        }

        #endregion
    }
}
