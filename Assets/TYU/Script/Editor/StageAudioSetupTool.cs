#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Stage;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace TYU.Script.Editor
{
    /// <summary>
    /// 4개 게임 씬(GameScene, Stage2Scene, Stage3Scene, MainMenu)에 오디오 구성을 일괄 적용합니다.
    /// - 스테이지 씬(3종): SoundManager(50개 SoundType 슬롯 + DesktopAudio.mixer), StageAudioDirector, GlobalUiClickSound, AudioListener 검증
    /// - 메인 메뉴: GlobalUiClickSound 및 AudioListener 검증
    /// - 무기 프리팹(BeamWeapon, SprayWeapon) _attackSound 직렬화 및 SharedCanvas 변형 상속 확인
    /// </summary>
    public static class StageAudioSetupTool
    {
        private readonly struct SoundEntrySpec
        {
            public readonly SoundType Type;
            public readonly string ClipPath;
            public readonly float Volume;
            public readonly float MinInterval;
            public readonly bool RandomizePitch;
            public readonly string[] VariantPaths;

            public SoundEntrySpec(
                SoundType type,
                string clipPath,
                float volume,
                float minInterval,
                bool randomizePitch,
                params string[] variantPaths)
            {
                Type = type;
                ClipPath = clipPath;
                Volume = volume;
                MinInterval = minInterval;
                RandomizePitch = randomizePitch;
                VariantPaths = variantPaths;
            }
        }

        private static readonly string[] STAGE_SCENE_PATHS =
        {
            "Assets/TYU/Scene/GameScene.unity",
            "Assets/TYU/Scene/Stage2Scene.unity",
            "Assets/TYU/Scene/Stage3Scene.unity"
        };

        private const string MAIN_MENU_SCENE_PATH = "Assets/TYU/Scene/MainMenu.unity";
        private const string MIXER_PATH = "Assets/Latte_Lover/LHS_PackageImport/01. Prefabs/_Test/taskb/Audio/DesktopAudio.mixer";
        private const string STAGE1_BGM_PATH = "Assets/_UmmaGgaturi_Resourse/Sound/_BGM/StageBattle_1.mp3";
        private const string STAGE2_BGM_PATH = "Assets/_UmmaGgaturi_Resourse/Sound/_BGM/StageBattle_2.mp3";
        private const string CLICK_SFX_PATH = "Assets/_UmmaGgaturi_Resourse/Sound/_SFX/UI/clicksoundeffect.mp3";

        private const string SFX_ROOT = "Assets/_UmmaGgaturi_Resourse/Sound/_SFX";
        private const string UI_SFX_ROOT = SFX_ROOT + "/UI";
        private const string GEN_SFX_ROOT = SFX_ROOT + "/Generated";

        private const string BEAM_WEAPON_PREFAB_PATH = "Assets/SUNFISHH/Prefabs/Player/Weapon/BeamWeapon.prefab";
        private const string SPRAY_WEAPON_PREFAB_PATH = "Assets/SUNFISHH/Prefabs/Player/Weapon/SprayWeapon.prefab";
        private const string SHARED_BEAM_VARIANT_PATH = "Assets/TYU/DataBase/Virus/MEMEZ/SharedCanvas/BeamWeapon.prefab";
        private const string SHARED_SPRAY_VARIANT_PATH = "Assets/TYU/DataBase/Virus/MEMEZ/SharedCanvas/SprayWeapon.prefab";

        // SoundType 1(Click) + R2(2..14) + R3(15..50) = 총 50개 유효 슬롯
        private static readonly SoundEntrySpec[] SOUND_SPECS =
        {
            // R1: 전역 클릭
            new(SoundType.Click, $"{UI_SFX_ROOT}/clicksoundeffect.mp3", 0.85f, 0f, false),

            // R2: 미할당 13종 (2 ~ 14)
            new(SoundType.Error, $"{UI_SFX_ROOT}/WindowXP_Error.ogg", 0.68f, 0.12f, false),
            new(SoundType.Warning, $"{UI_SFX_ROOT}/WindowXP_notify.ogg", 0.62f, 0.15f, false),
            new(SoundType.Fear, $"{GEN_SFX_ROOT}/SFX_Fear_Stinger.wav", 0.72f, 0.30f, false),
            new(SoundType.Attack, $"{GEN_SFX_ROOT}/SFX_Attack_Default.wav", 0.58f, 0.05f, true),
            new(SoundType.EnemyKill, $"{SFX_ROOT}/PixelExplosion.ogg", 0.52f, 0.08f, true),
            new(SoundType.PlayerHit, $"{GEN_SFX_ROOT}/SFX_PlayerHit.wav", 0.75f, 0.10f, true),
            new(SoundType.Danger, $"{GEN_SFX_ROOT}/SFX_Danger_Loop.wav", 0.42f, 0f, false),
            new(SoundType.Dash, $"{GEN_SFX_ROOT}/SFX_Dash.wav", 0.65f, 0.08f, true),
            new(SoundType.Heal, $"{GEN_SFX_ROOT}/SFX_Heal.wav", 0.60f, 0.10f, false),
            new(SoundType.Debuff, $"{UI_SFX_ROOT}/duolingo-wrong.mp3", 0.62f, 0.12f, false),
            new(SoundType.DebuffClear, $"{GEN_SFX_ROOT}/SFX_DebuffClear.wav", 0.60f, 0.12f, false),
            new(SoundType.PlayerDead, $"{UI_SFX_ROOT}/blue-screen.mp3", 0.85f, 0.50f, false),
            new(SoundType.MemzAppear, $"{SFX_ROOT}/vine-boom.mp3", 0.78f, 0.30f, false),

            // R3: 무기 / 전투 공통 (15 ~ 22)
            new(SoundType.WeaponClonePlace, $"{GEN_SFX_ROOT}/SFX_Weapon_ClonePlace.wav", 0.60f, 0.05f, false),
            new(SoundType.WeaponCloneShot, $"{GEN_SFX_ROOT}/SFX_Weapon_CloneShot.wav", 0.35f, 0.14f, true),
            new(SoundType.WeaponFirewallDeploy, $"{GEN_SFX_ROOT}/SFX_Weapon_FirewallDeploy.wav", 0.68f, 0.06f, false),
            new(SoundType.WeaponFirewallBlock, $"{GEN_SFX_ROOT}/SFX_Weapon_FirewallBlock.wav", 0.45f, 0.12f, true),
            new(SoundType.WeaponBeam, $"{GEN_SFX_ROOT}/SFX_Weapon_Beam.wav", 0.62f, 0.05f, true),
            new(SoundType.WeaponSpray, $"{GEN_SFX_ROOT}/SFX_Weapon_Spray.wav", 0.55f, 0.05f, true),
            new(
                SoundType.EnemyHit,
                $"{SFX_ROOT}/hit1.ogg",
                0.50f,
                0.08f,
                true,
                $"{SFX_ROOT}/hit1.ogg",
                $"{SFX_ROOT}/hit2.ogg",
                $"{SFX_ROOT}/hit3.ogg"),
            new(SoundType.EnemyHitWeak, $"{SFX_ROOT}/pixelSFX.ogg", 0.58f, 0.08f, true),

            // R3: 성장 / OS UI (23 ~ 29)
            new(SoundType.LevelUp, $"{UI_SFX_ROOT}/WindowXP_UI1.ogg", 0.72f, 0.25f, false),
            new(SoundType.UpgradeOpen, $"{UI_SFX_ROOT}/WindowXP_UI2.ogg", 0.62f, 0.10f, false),
            new(SoundType.UpgradeSelect, $"{UI_SFX_ROOT}/duolingo-correct.mp3", 0.72f, 0.10f, false),
            new(SoundType.ChatSend, $"{GEN_SFX_ROOT}/SFX_Chat_Send.wav", 0.62f, 0.08f, false),
            new(SoundType.ChatReceive, $"{GEN_SFX_ROOT}/SFX_Chat_Receive.wav", 0.65f, 0.12f, false),
            new(SoundType.DownloadComplete, $"{UI_SFX_ROOT}/WindowXP_UI3.ogg", 0.68f, 0.20f, false),
            new(SoundType.InstallComplete, $"{UI_SFX_ROOT}/buy_1.mp3", 0.75f, 0.20f, false),

            // R3: Stage 1 MEMEZ (30 ~ 35)
            new(SoundType.MemezTeleport, $"{GEN_SFX_ROOT}/SFX_Memez_Teleport.wav", 0.62f, 0.15f, false),
            new(SoundType.NyanCat, $"{SFX_ROOT}/nyancatSFX.ogg", 0.62f, 0.50f, false),
            new(SoundType.GlitchShort, $"{GEN_SFX_ROOT}/SFX_Glitch_Short.wav", 0.58f, 0.14f, false),
            new(SoundType.MemezGlitch, $"{GEN_SFX_ROOT}/SFX_Memez_ScreenGlitch.wav", 0.65f, 0.12f, false),
            new(SoundType.BossSummon, $"{GEN_SFX_ROOT}/SFX_Boss_Summon.wav", 0.62f, 0.15f, false),
            new(SoundType.WindowDrift, $"{GEN_SFX_ROOT}/SFX_Window_Drift.wav", 0.60f, 0.20f, false),

            // R3: Stage 2 Bonzi (36 ~ 40)
            new(SoundType.BonziJump, $"{GEN_SFX_ROOT}/SFX_Bonzi_Jump.wav", 0.65f, 0.20f, false),
            new(SoundType.BonziLand, $"{GEN_SFX_ROOT}/SFX_Bonzi_Land.wav", 0.72f, 0.20f, false),
            new(SoundType.BananaThrow, $"{GEN_SFX_ROOT}/SFX_Banana_Throw.wav", 0.55f, 0.08f, true),
            new(SoundType.HeyWarn, $"{GEN_SFX_ROOT}/SFX_Hey_Warn.wav", 0.62f, 0.15f, false),
            new(SoundType.HeyShockwave, $"{GEN_SFX_ROOT}/SFX_Hey_Shockwave.wav", 0.75f, 0.15f, false),

            // R3: Stage 3 ILOVEYOU (41 ~ 49)
            new(SoundType.LoveLetterAim, $"{GEN_SFX_ROOT}/SFX_LoveLetter_Aim.wav", 0.58f, 0.20f, false),
            new(SoundType.LoveLetterFire, $"{GEN_SFX_ROOT}/SFX_LoveLetter_Fire.wav", 0.62f, 0.06f, true),
            new(SoundType.LoveLetterParry, $"{SFX_ROOT}/parry-ultrakill.mp3", 0.85f, 0.02f, false),
            new(SoundType.BubbleRush, $"{GEN_SFX_ROOT}/SFX_Bubble_Rush.wav", 0.65f, 0.15f, true),
            new(SoundType.CorruptionActivate, $"{GEN_SFX_ROOT}/SFX_Corruption_Activate.wav", 0.65f, 0.15f, false),
            new(SoundType.BubblePop, $"{GEN_SFX_ROOT}/SFX_Bubble_Pop.wav", 0.52f, 0.08f, true),
            new(SoundType.TypingTick, $"{GEN_SFX_ROOT}/SFX_Typing_Tick.wav", 0.42f, 0.04f, true),
            new(SoundType.CloneCorrupt, $"{GEN_SFX_ROOT}/SFX_Clone_Corrupt.wav", 0.68f, 0.12f, false),
            new(SoundType.EnemyShot, $"{GEN_SFX_ROOT}/SFX_Enemy_Shot.wav", 0.38f, 0.18f, true),

            // R3: 스테이지 클리어 (50)
            new(SoundType.StageClear, $"{GEN_SFX_ROOT}/SFX_Stage_Clear.wav", 0.75f, 0.50f, false)
        };

        [MenuItem("TYU/Audio/Setup GameScene Audio")]
        public static void SetupGameSceneAudio()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MIXER_PATH);
            AudioMixerGroup bgmGroup = FindMixerGroup(mixer, "BGM");
            AudioMixerGroup sfxGroup = FindMixerGroup(mixer, "SFX");
            var stage1Bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(STAGE1_BGM_PATH);
            var stage2Bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(STAGE2_BGM_PATH);
            var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(CLICK_SFX_PATH);

            // 1) 무기 베이스 프리팹 _attackSound 직렬화 및 SharedCanvas 변형 상속 검증
            SetupWeaponPrefabs();

            // 2) 스테이지 씬 3종 + 메인 메뉴 씬 일괄 셋업
            int configuredSlots = 0;
            foreach (string scenePath in STAGE_SCENE_PATHS)
            {
                int slots = SetupScene(scenePath, bgmGroup, sfxGroup, stage1Bgm, stage2Bgm, clickClip, isStageScene: true);
                if (slots > 0) configuredSlots = slots;
            }

            SetupScene(MAIN_MENU_SCENE_PATH, bgmGroup, sfxGroup, stage1Bgm, stage2Bgm, clickClip, isStageScene: false);

            AssetDatabase.SaveAssets();
            Debug.Log($"[StageAudioSetupTool] 전체 게임 씬 및 무기 프리팹 오디오 셋업 완료! (Slots={configuredSlots}/{SOUND_SPECS.Length}, Stage1={stage1Bgm?.name}, Stage2={stage2Bgm?.name}, Click={clickClip?.name}, BGMGroup={bgmGroup?.name}, SFXGroup={sfxGroup?.name})");
        }

        private static void SetupWeaponPrefabs()
        {
            SetWeaponAttackSound(BEAM_WEAPON_PREFAB_PATH, SoundType.WeaponBeam);
            SetWeaponAttackSound(SPRAY_WEAPON_PREFAB_PATH, SoundType.WeaponSpray);

            EnsureVariantWeaponAttackSound(SHARED_BEAM_VARIANT_PATH, SoundType.WeaponBeam);
            EnsureVariantWeaponAttackSound(SHARED_SPRAY_VARIANT_PATH, SoundType.WeaponSpray);
        }

        private static void SetWeaponAttackSound(string prefabPath, SoundType expectedSound)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogError($"[StageAudioSetupTool] 무기 프리팹을 로드할 수 없습니다: {prefabPath}");
                return;
            }

            try
            {
                var weapon = root.GetComponent<AbstractWeapon>();
                if (weapon == null)
                {
                    Debug.LogError($"[StageAudioSetupTool] AbstractWeapon 컴포넌트를 찾을 수 없습니다: {prefabPath}");
                    return;
                }

                var so = new SerializedObject(weapon);
                SerializedProperty attackSoundProp = so.FindProperty("_attackSound");
                if (attackSoundProp == null)
                {
                    Debug.LogError($"[StageAudioSetupTool] _attackSound 필드를 찾을 수 없습니다: {prefabPath}");
                    return;
                }

                if (attackSoundProp.intValue != (int)expectedSound)
                {
                    attackSoundProp.intValue = (int)expectedSound;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureVariantWeaponAttackSound(string variantPath, SoundType expectedSound)
        {
            var variantAsset = AssetDatabase.LoadAssetAtPath<GameObject>(variantPath);
            if (variantAsset == null)
            {
                Debug.LogWarning($"[StageAudioSetupTool] 변형 프리팹을 찾을 수 없습니다: {variantPath}");
                return;
            }

            var weapon = variantAsset.GetComponent<AbstractWeapon>();
            if (weapon == null)
            {
                Debug.LogError($"[StageAudioSetupTool] 변형 프리팹에서 AbstractWeapon을 찾을 수 없습니다: {variantPath}");
                return;
            }

            var so = new SerializedObject(weapon);
            SerializedProperty attackSoundProp = so.FindProperty("_attackSound");
            if (attackSoundProp == null)
            {
                Debug.LogError($"[StageAudioSetupTool] 변형 프리팹에서 _attackSound를 찾을 수 없습니다: {variantPath}");
                return;
            }

            // 베이스 프리팹 상속값이 다르면 오버라이드를 제거하거나 기대값으로 맞춥니다.
            if (attackSoundProp.intValue != (int)expectedSound)
            {
                SetWeaponAttackSound(variantPath, expectedSound);
            }
        }

        private static int SetupScene(
            string scenePath,
            AudioMixerGroup bgmGroup,
            AudioMixerGroup sfxGroup,
            AudioClip stage1Bgm,
            AudioClip stage2Bgm,
            AudioClip clickClip,
            bool isStageScene)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"[StageAudioSetupTool] 씬을 찾을 수 없어 건너뜁니다: {scenePath}");
                return 0;
            }

            Scene existing = SceneManager.GetSceneByPath(scenePath);
            bool alreadyLoaded = existing.IsValid() && existing.isLoaded;
            Scene target = alreadyLoaded
                ? existing
                : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

            int configuredSoundCount = 0;

            try
            {
                if (isStageScene)
                {
                    // 1) SoundManager: 미배치 씬(Stage2Scene/Stage3Scene)이면 생성 후 50개 슬롯·믹서·무음 규칙 일괄 직렬화
                    var soundManager = FindInScene<SoundManager>(target);
                    if (soundManager == null)
                    {
                        var go = new GameObject("SoundManager");
                        SceneManager.MoveGameObjectToScene(go, target);
                        soundManager = go.AddComponent<SoundManager>();
                    }

                    configuredSoundCount = ConfigureSoundManager(soundManager, bgmGroup, sfxGroup);

                    // 2) BonziGameBattle의 EventChannelSO 참조 확보
                    EventChannelSO bonziChannel = null;
                    var bonziBattle = FindInScene<BonziGameBattle>(target);
                    if (bonziBattle != null)
                    {
                        var chField = typeof(BonziGameBattle).GetField("channel", BindingFlags.Instance | BindingFlags.NonPublic);
                        bonziChannel = chField?.GetValue(bonziBattle) as EventChannelSO;
                    }

                    // 3) StageAudioDirector 배치 및 연결
                    var director = FindInScene<StageAudioDirector>(target);
                    if (director == null)
                    {
                        var go = new GameObject("StageAudioDirector");
                        SceneManager.MoveGameObjectToScene(go, target);
                        director = go.AddComponent<StageAudioDirector>();
                    }

                    var soDir = new SerializedObject(director);
                    SetObject(soDir, "bgmGroup", bgmGroup);
                    SetObject(soDir, "sfxGroup", sfxGroup);
                    SetObject(soDir, "stage1BattleBgm", stage1Bgm);
                    SetObject(soDir, "stage2BattleBgm", stage2Bgm);
                    SetObject(soDir, "stage2BattleChannel", bonziChannel);
                    soDir.ApplyModifiedPropertiesWithoutUndo();
                }

                // 4) GlobalUiClickSound 배치 및 연결 (4개 씬 모두 필수)
                var clicker = FindInScene<GlobalUiClickSound>(target);
                if (clicker == null)
                {
                    var go = new GameObject("GlobalUiClickSound");
                    SceneManager.MoveGameObjectToScene(go, target);
                    clicker = go.AddComponent<GlobalUiClickSound>();
                }

                var soClick = new SerializedObject(clicker);
                SetObject(soClick, "clickClip", clickClip);
                SetObject(soClick, "sfxGroup", sfxGroup);
                soClick.ApplyModifiedPropertiesWithoutUndo();

                // 5) 활성 AudioListener 개수 검증 (정확히 1개여야 함)
                ValidateActiveAudioListeners(target, scenePath);

                EditorSceneManager.MarkSceneDirty(target);
                EditorSceneManager.SaveScene(target);
            }
            finally
            {
                if (!alreadyLoaded)
                    EditorSceneManager.CloseScene(target, true);
            }

            return configuredSoundCount;
        }

        private static int ConfigureSoundManager(
            SoundManager soundManager,
            AudioMixerGroup bgmGroup,
            AudioMixerGroup sfxGroup)
        {
            var soSm = new SerializedObject(soundManager);

            // R1 회귀 방지 계약: 자체 UI 클릭음 비활성화, gameOverBgm null, sceneBgms 비움
            var uiClickProp = soSm.FindProperty("uiClickSound");
            if (uiClickProp != null) uiClickProp.boolValue = false;

            SetObject(soSm, "gameOverBgm", null);

            var sceneBgmsProp = soSm.FindProperty("sceneBgms");
            if (sceneBgmsProp != null && sceneBgmsProp.isArray)
                sceneBgmsProp.ClearArray();

            if (bgmGroup != null) SetObject(soSm, "bgmGroup", bgmGroup);
            if (sfxGroup != null) SetObject(soSm, "sfxGroup", sfxGroup);

            int validCount = 0;
            var soundsProp = soSm.FindProperty("sounds");
            if (soundsProp != null && soundsProp.isArray)
            {
                soundsProp.ClearArray();
                soundsProp.arraySize = SOUND_SPECS.Length;

                for (int i = 0; i < SOUND_SPECS.Length; i++)
                {
                    SoundEntrySpec spec = SOUND_SPECS[i];
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(spec.ClipPath);
                    if (clip == null)
                        Debug.LogError($"[StageAudioSetupTool] SoundType.{spec.Type} 클립을 로드할 수 없습니다: {spec.ClipPath}");

                    SerializedProperty entry = soundsProp.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("type").intValue = (int)spec.Type;
                    entry.FindPropertyRelative("clip").objectReferenceValue = clip;
                    entry.FindPropertyRelative("volume").floatValue = spec.Volume;
                    entry.FindPropertyRelative("randomizePitch").boolValue = spec.RandomizePitch;

                    SerializedProperty minIntervalProp = entry.FindPropertyRelative("minInterval");
                    if (minIntervalProp != null)
                        minIntervalProp.floatValue = spec.MinInterval;

                    SerializedProperty variantsProp = entry.FindPropertyRelative("variants");
                    if (variantsProp != null && variantsProp.isArray)
                    {
                        if (spec.VariantPaths != null && spec.VariantPaths.Length > 0)
                        {
                            var loadedVariants = new List<AudioClip>(spec.VariantPaths.Length);
                            for (int v = 0; v < spec.VariantPaths.Length; v++)
                            {
                                var variantClip = AssetDatabase.LoadAssetAtPath<AudioClip>(spec.VariantPaths[v]);
                                if (variantClip == null)
                                    Debug.LogError($"[StageAudioSetupTool] SoundType.{spec.Type} 바리에이션 클립을 로드할 수 없습니다: {spec.VariantPaths[v]}");
                                else
                                    loadedVariants.Add(variantClip);
                            }

                            variantsProp.arraySize = loadedVariants.Count;
                            for (int v = 0; v < loadedVariants.Count; v++)
                                variantsProp.GetArrayElementAtIndex(v).objectReferenceValue = loadedVariants[v];
                        }
                        else
                        {
                            variantsProp.ClearArray();
                        }
                    }

                    if (clip != null)
                        validCount++;
                }
            }

            soSm.ApplyModifiedPropertiesWithoutUndo();
            return validCount;
        }

        private static void ValidateActiveAudioListeners(Scene scene, string scenePath)
        {
            int activeCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                AudioListener[] listeners = root.GetComponentsInChildren<AudioListener>(true);
                for (int i = 0; i < listeners.Length; i++)
                {
                    AudioListener listener = listeners[i];
                    if (listener != null && listener.enabled && listener.gameObject.activeInHierarchy)
                        activeCount++;
                }
            }

            if (activeCount != 1)
                Debug.LogError($"[StageAudioSetupTool] {scenePath}의 활성 AudioListener가 1개가 아닙니다. (현재={activeCount})");
        }

        private static AudioMixerGroup FindMixerGroup(AudioMixer mixer, string groupName)
        {
            if (mixer == null)
                return null;

            var groups = mixer.FindMatchingGroups(groupName);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        private static void SetObject(SerializedObject so, string propName, Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
                prop.objectReferenceValue = value;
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
