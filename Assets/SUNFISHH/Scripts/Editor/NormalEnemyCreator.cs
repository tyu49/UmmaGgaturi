using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Feedback;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Status;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.EditorTool
{
    // 일반 몬스터 8종 데이터/프리팹 생성 (이미 있는 에셋은 건너뜀)
    public static class NormalEnemyCreator
    {
        private const string ROOT = "Assets/SUNFISHH";
        private const string BASE_PREFAB = ROOT + "/Prefabs/Enemy/TestEnemy.prefab";
        private const string PREFAB_DIR = ROOT + "/Prefabs/Enemy/Normal";
        private const string DATA_DIR = ROOT + "/Data/Normal";
        private const string SPRITE_DIR = "Assets/_UmmaGgaturi_Resourse/Sprite/Enemy";
        private const string DISSOLVE_MAT = ROOT + "/Shader/AgentDissolve.mat";
        private const string SHOT_SOURCE = ROOT + "/Prefabs/Player/Weapon/Spawn/CloneShot.prefab";
        private const string SHOT_PREFAB = PREFAB_DIR + "/EnemyShot.prefab";
        private const string DAMAGE_TEXT = ROOT + "/Prefabs/UI/EnemyDamage.prefab";
        private const string HEAL_TEXT = ROOT + "/Prefabs/UI/EnemyHeal.prefab";
        private const string CIRCLE_GUID = "83e3e0fbc11c1774db3583d03e115ad7";
        private const string UMMA_PREFAB = ROOT + "/Prefabs/Window/Umma.prefab";

        private class Spec
        {
            public string Name;
            public Type Script;
            public string Sprite;
            public int Hp;
            public float Speed;
            public int Damage;
            public float Detect;
            public float AttackRange;
            public float CoolTime;
            public VaccineType Weakness;
            public float Weight;
            public int Xp;
            public string DisplayName;
            public Action<GameObject, AbstractEnemy> Setup;
        }

        // 이미지 번호는 기획서 표 순서로 가정 (확인 필요)
        private static readonly Spec[] Specs =
        {
            new() { Name = "WarningError", Script = typeof(WarningErrorEnemy), Sprite = "Enemy01.png",
                Hp = 30, Speed = 192, Damage = 12, Detect = 400, AttackRange = 60, CoolTime = 1f, Weakness = VaccineType.Scanner, Weight = 1f, Xp = 4, DisplayName = "경고 오류",
                Setup = (go, e) => SetFields(e, ("dashWindup", 0.2f), ("dashSpeed", 500f), ("dashTime", 0.15f), ("contactRange", 40f)) },

            new() { Name = "UnknownError", Script = typeof(UnknownErrorEnemy), Sprite = "Enemy02.png",
                Hp = 40, Speed = 128, Damage = 8, Detect = 450, AttackRange = 350, CoolTime = 2f, Weakness = VaccineType.Firewall, Weight = 0.7f, Xp = 2, DisplayName = "미확인 오류",
                Setup = (go, e) =>
                {
                    SetFields(e, ("keepDistance", 250f), ("shotSpeed", 400f));
                    SetRef(e, "shotPrefab", AssetDatabase.LoadAssetAtPath<Projectile>(SHOT_PREFAB));
                } },

            new() { Name = "BlockError", Script = typeof(BlockErrorEnemy), Sprite = "Enemy03.png",
                Hp = 70, Speed = 96, Damage = 7, Detect = 400, AttackRange = 100, CoolTime = 1f, Weakness = VaccineType.Patch, Weight = 0.8f, Xp = 4, DisplayName = "차단 오류",
                Setup = (go, e) => SetRef(e, "waveVisual", CreateCircle(go, "WaveVisual", 100f, new Color(0.3f, 0.6f, 1f, 0.45f)).transform) },

            new() { Name = "RecoveryError", Script = typeof(RecoveryErrorEnemy), Sprite = "Enemy04.png",
                Hp = 45, Speed = 112, Damage = 0, Detect = 400, AttackRange = 150, CoolTime = 3f, Weakness = VaccineType.Clone, Weight = 0.4f, Xp = 3, DisplayName = "복구 오류",
                Setup = (go, e) => SetRef(e, "supportRing", CreateRing(go, "SupportRing", new Color(0.3f, 1f, 0.4f, 0.5f))) },

            new() { Name = "OverloadError", Script = typeof(OverloadErrorEnemy), Sprite = "Enemy05.png",
                Hp = 50, Speed = 120, Damage = 18, Detect = 400, AttackRange = 150, CoolTime = 2.5f, Weakness = VaccineType.Firewall, Weight = 0.6f, Xp = 3, DisplayName = "과부하 오류",
                Setup = (go, e) =>
                {
                    SetFields(e, ("dashWindup", 1f), ("dashSpeed", 900f), ("dashTime", 0.3f), ("contactRange", 40f));
                    SetRef(e, "dashIndicator", CreateImage(go, "DashIndicator", new Color(1f, 0.2f, 0.1f, 0.6f), null).rectTransform);
                } },

            new() { Name = "RepelError", Script = typeof(RepelErrorEnemy), Sprite = "Enemy06.png",
                Hp = 55, Speed = 120, Damage = 6, Detect = 400, AttackRange = 100, CoolTime = 1.5f, Weakness = VaccineType.Scanner, Weight = 0.6f, Xp = 3, DisplayName = "반발 오류",
                Setup = (go, e) =>
                {
                    SetFields(e, ("pushDistance", 120f));
                    SetRef(e, "waveVisual", CreateCircle(go, "WaveVisual", 100f, new Color(1f, 0.8f, 0.2f, 0.45f)).transform);
                } },

            new() { Name = "LockError", Script = typeof(LockErrorEnemy), Sprite = "Enemy07_Fix.png",
                Hp = 80, Speed = 88, Damage = 0, Detect = 400, AttackRange = 150, CoolTime = 4f, Weakness = VaccineType.Patch, Weight = 0.4f, Xp = 4, DisplayName = "잠금 오류",
                Setup = (go, e) =>
                {
                    SetFields(e, ("shieldAmount", 15f), ("shieldMax", 30f));
                    SetRef(e, "supportRing", CreateRing(go, "SupportRing", new Color(0.3f, 0.7f, 1f, 0.5f)));
                } },

            new() { Name = "RunawayError", Script = typeof(RunawayErrorEnemy), Sprite = "Enemy08.png",
                Hp = 25, Speed = 168, Damage = 30, Detect = 400, AttackRange = 60, CoolTime = 3f, Weakness = VaccineType.Clone, Weight = 0.5f, Xp = 2, DisplayName = "폭주 오류",
                Setup = (go, e) =>
                {
                    SetFields(e, ("fuseTime", 1.5f), ("explodeRadius", 120f));
                    SetRef(e, "rangeVisual", CreateCircle(go, "RangeVisual", 120f, new Color(1f, 0.15f, 0.1f, 0.35f)).transform);
                } },
        };

        // 생성 테이블 밖의 몬스터 (이름, 경험치, 표시 이름)
        private static readonly (string name, int xp, string displayName)[] ExtraXp =
        {
            ("SecurityError", 4, "보안 오류"),
            ("VulnerabilityError", 4, "취약점 오류"),
        };

        [MenuItem("SUNFISHH/Enemy/4. 경험치·표시 이름 채우기")]
        public static void FillXp()
        {
            int count = 0;
            foreach (var spec in Specs)
                if (SetXp(spec.Name, spec.Xp, spec.DisplayName)) count++;
            foreach (var (enemyName, xp, displayName) in ExtraXp)
                if (SetXp(enemyName, xp, displayName)) count++;

            AssetDatabase.SaveAssets();
            Debug.Log($"[NormalEnemyCreator] 경험치 설정 {count}개");
        }

        // 폴더 위치와 상관없이 같은 이름의 Data를 찾음
        private static bool SetXp(string assetName, int xp, string displayName)
        {
            bool found = false;
            foreach (var guid in AssetDatabase.FindAssets($"t:EnemyDataSO {assetName}", new[] { ROOT }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != assetName) continue;

                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path));
                so.FindProperty("<Xp>k__BackingField").intValue = xp;
                so.FindProperty("<DisplayName>k__BackingField").stringValue = displayName;
                so.ApplyModifiedPropertiesWithoutUndo();
                found = true;
            }
            return found;
        }

        [MenuItem("SUNFISHH/Enemy/1. 기본 적에 사망·회복·보호막 표시 추가")]
        public static void SetupBasePrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(BASE_PREFAB);
            try
            {
                if (root.transform.Find("DeadFeedback") == null)
                {
                    var dead = CreateChild(root, "DeadFeedback");
                    dead.AddComponent<FeedbackPlayer>();
                    var dissolve = dead.AddComponent<DissolveFeedback>();
                    SetRef(dissolve, "dissolveMaterial", AssetDatabase.LoadAssetAtPath<Material>(DISSOLVE_MAT));
                }

                if (root.transform.Find("HealFeedback") == null)
                {
                    var heal = CreateChild(root, "HealFeedback");
                    heal.AddComponent<FeedbackPlayer>();
                    var text = heal.AddComponent<DamageTextFeedback>();
                    SetRef(text, "textPrefab", CreateHealText());
                    SetString(text, "prefix", "+");
                }

                if (root.transform.Find("ShieldVisual") == null)
                {
                    var shield = CreateCircle(root, "ShieldVisual", 24f, new Color(0.3f, 0.7f, 1f, 0.4f));
                    var visual = root.AddComponent<StatusVisual>();
                    SetRef(visual, "visual", shield);
                }

                PrefabUtility.SaveAsPrefabAsset(root, BASE_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[NormalEnemyCreator] TestEnemy 설정 완료");
        }

        [MenuItem("SUNFISHH/Enemy/2. 일반 몬스터 8종 생성")]
        public static void CreateAll()
        {
            EnsureFolder(PREFAB_DIR);
            EnsureFolder(DATA_DIR);
            CreateShotPrefab();

            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BASE_PREFAB);
            foreach (var spec in Specs)
            {
                var data = CreateData(spec);
                string path = $"{PREFAB_DIR}/{spec.Name}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                go.name = spec.Name;

                foreach (var old in go.GetComponents<AbstractEnemy>())
                    UnityEngine.Object.DestroyImmediate(old);

                var enemy = (AbstractEnemy)go.AddComponent(spec.Script);
                SetRef(enemy, "data", data);
                SetVector(enemy, "_rangeOffset", new Vector2(30f, 30f));
                SetInt(enemy, "rangeLayer", LayerMask.GetMask("Range"));

                SetSprite(go, spec.Sprite);
                spec.Setup?.Invoke(go, enemy);

                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[NormalEnemyCreator] 일반 몬스터 생성 완료");
        }

        [MenuItem("SUNFISHH/Enemy/3. Umma 스포너에 8종 등록")]
        public static void RegisterSpawner()
        {
            var root = PrefabUtility.LoadPrefabContents(UMMA_PREFAB);
            try
            {
                var spawner = root.GetComponentInChildren<EnemySpawner>(true);
                if (spawner == null)
                {
                    Debug.LogWarning("[NormalEnemyCreator] Umma에서 EnemySpawner를 못 찾음");
                    return;
                }

                var so = new SerializedObject(spawner);
                var list = so.FindProperty("enemies");
                foreach (var spec in Specs)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<AbstractEnemy>($"{PREFAB_DIR}/{spec.Name}.prefab");
                    if (prefab == null || Contains(list, prefab)) continue;

                    int i = list.arraySize;
                    list.InsertArrayElementAtIndex(i);
                    var entry = list.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                    entry.FindPropertyRelative("weight").floatValue = spec.Weight;
                    entry.FindPropertyRelative("prewarm").intValue = 2;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, UMMA_PREFAB);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[NormalEnemyCreator] 스포너 등록 완료");
        }

        #region 에셋

        private static EnemyDataSO CreateData(Spec spec)
        {
            string path = $"{DATA_DIR}/{spec.Name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path);
            if (data != null) return data;

            data = ScriptableObject.CreateInstance<EnemyDataSO>();
            AssetDatabase.CreateAsset(data, path);

            var so = new SerializedObject(data);
            so.FindProperty("<EnemyName>k__BackingField").stringValue = spec.Name;
            so.FindProperty("<MaxHp>k__BackingField").intValue = spec.Hp;
            so.FindProperty("<MoveSpeed>k__BackingField").floatValue = spec.Speed;
            so.FindProperty("<AttackDamage>k__BackingField").intValue = spec.Damage;
            so.FindProperty("<DetectRange>k__BackingField").floatValue = spec.Detect;
            so.FindProperty("<AttackRange>k__BackingField").floatValue = spec.AttackRange;
            so.FindProperty("<AttackCoolTime>k__BackingField").floatValue = spec.CoolTime;
            so.FindProperty("<Weakness>k__BackingField").enumValueIndex = (int)spec.Weakness;
            so.FindProperty("<DeadDestroyDelay>k__BackingField").floatValue = 0.8f;
            so.FindProperty("<Xp>k__BackingField").intValue = spec.Xp;
            so.FindProperty("<DisplayName>k__BackingField").stringValue = spec.DisplayName;
            so.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        private static void CreateShotPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SHOT_PREFAB) != null) return;
            AssetDatabase.CopyAsset(SHOT_SOURCE, SHOT_PREFAB);

            var root = PrefabUtility.LoadPrefabContents(SHOT_PREFAB);
            root.name = "EnemyShot";
            root.GetComponent<Image>().color = new Color(1f, 0.25f, 0.2f, 1f);
            ((RectTransform)root.transform).sizeDelta = new Vector2(16f, 16f);
            PrefabUtility.SaveAsPrefabAsset(root, SHOT_PREFAB);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static TextMeshProUGUI CreateHealText()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HEAL_TEXT) == null)
            {
                AssetDatabase.CopyAsset(DAMAGE_TEXT, HEAL_TEXT);
                var root = PrefabUtility.LoadPrefabContents(HEAL_TEXT);
                root.name = "EnemyHeal";
                root.GetComponentInChildren<TextMeshProUGUI>(true).color = new Color(0.3f, 1f, 0.4f, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, HEAL_TEXT);
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<TextMeshProUGUI>(HEAL_TEXT);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static bool Contains(SerializedProperty list, UnityEngine.Object prefab)
        {
            for (int i = 0; i < list.arraySize; ++i)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == prefab) return true;
            return false;
        }

        #endregion

        #region 오브젝트

        private static void SetSprite(GameObject go, string fileName)
        {
            var sprite = AssetDatabase.LoadAllAssetsAtPath($"{SPRITE_DIR}/{fileName}").OfType<Sprite>().FirstOrDefault();
            var image = go.GetComponentInChildren<AgentRenderer>(true)?.GetComponent<Image>();
            if (sprite == null || image == null)
            {
                Debug.LogWarning($"[NormalEnemyCreator] {go.name}: 스프라이트 {fileName} 적용 실패");
                return;
            }
            image.sprite = sprite;
        }

        private static GameObject CreateChild(GameObject parent, string childName)
        {
            var go = new GameObject(childName, typeof(RectTransform));
            go.layer = parent.layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static Image CreateImage(GameObject parent, string childName, Color color, Sprite sprite)
        {
            var go = CreateChild(parent, childName);
            go.layer = 5;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            go.SetActive(false);
            return image;
        }

        // 반지름은 월드 기준
        private static GameObject CreateCircle(GameObject parent, string childName, float radius, Color color)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(CIRCLE_GUID));
            var image = CreateImage(parent, childName, color, sprite);
            image.transform.SetAsFirstSibling(); // 몬스터 이미지 뒤에 그림
            AbstractWeapon.SetWorldSize(image.rectTransform, Vector2.one * (radius * 2f));
            return image.gameObject;
        }

        private static RingPulse CreateRing(GameObject parent, string childName, Color color)
        {
            var circle = CreateCircle(parent, childName, 10f, color);
            return circle.AddComponent<RingPulse>();
        }

        #endregion

        #region SerializedObject

        private static void SetFields(UnityEngine.Object target, params (string name, float value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (fieldName, value) in fields)
            {
                var p = so.FindProperty(fieldName);
                if (p != null) p.floatValue = value;
                else Debug.LogWarning($"[NormalEnemyCreator] {target.GetType().Name}.{fieldName} 없음");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRef(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(UnityEngine.Object target, string fieldName, string value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector(UnityEngine.Object target, string fieldName, Vector2 value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).vector2Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(UnityEngine.Object target, string fieldName, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(fieldName).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion
    }
}
