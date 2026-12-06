using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    // 스테이지마다 에셋 하나 (2~4스테이지는 에셋만 추가)
    [CreateAssetMenu(fileName = "StageSettings", menuName = "SUNFISHH/Stage/StageSettings")]
    public class StageSettingsSO : ScriptableObject
    {
        [Serializable]
        public class WindowSlot
        {
            public string displayName;
            public VaccineType weakness; // 이 약점의 몬스터만 이 창에서 나옴
        }

        [field: Header("Danger")]
        [field: SerializeField] public float MaxDanger { get; private set; } = 100f;
        [field: SerializeField] public float[] StartDangerByTrap { get; private set; } = { 0f, 15f, 30f, 45f }; // 인덱스 = 함정 수, 마지막 = 그 이상

        [field: Header("Intro")]
        [field: SerializeField] public float IntroTime { get; private set; } = 3f;
        [field: SerializeField] public string IntroTitle { get; private set; } = "시스템 정밀 검사... 메모리 정화";
        [field: SerializeField] public string IntroSubFormat { get; private set; } = "{0}초 후 시작";
        [field: SerializeField] public string StartTitle { get; private set; } = "FINAL WAVE";
        [field: SerializeField] public string StartSub { get; private set; }
        [field: SerializeField] public Color NoticeColor { get; private set; } = new(1f, 0.3f, 0.3f, 1f);
        [field: SerializeField] public float StartShakeTime { get; private set; } = 0.4f;
        [field: SerializeField] public float StartShakeStrength { get; private set; } = 12f;

        [field: Header("Monster")]
        [field: SerializeField] public EnemySpawner.SpawnEntry[] Monsters { get; private set; }
        [field: SerializeField] public WindowSlot[] Windows { get; private set; } // 순서 = StageFlow.spawners 순서
        [field: SerializeField] public float[] CountRateByTrap { get; private set; } = { 1f, 1f, 1.5f, 2f };

        [field: Header("Folder")]
        [field: SerializeField] public int FolderStartCount { get; private set; } = 1;
        [field: SerializeField] public int FolderMaxCount { get; private set; } = 5;
        [field: SerializeField] public float FolderInterval { get; private set; } = 8f;
        [field: SerializeField] public Vector2 FolderSize { get; private set; } = new(40f, 40f);

        [field: Header("Trash Can")]
        [field: SerializeField] public int TrashCount { get; private set; } = 1;
        [field: SerializeField] public Vector2 TrashSize { get; private set; } = new(56f, 56f);
        [field: SerializeField] public float TrashEdgeMargin { get; private set; } = 30f; // 창 좌우 끝에서 띄울 거리

        [field: Header("Spawn Clearance")]
        [field: SerializeField] public float SpawnClearance { get; private set; } = 50f; // 플레이어·몬스터와 최소 거리

        public int TierOf(int trapCount) => Mathf.Clamp(trapCount, 0, StartDangerByTrap.Length - 1);

        public float StartDangerOf(int trapCount) => StartDangerByTrap.Length == 0 ? 0f : StartDangerByTrap[TierOf(trapCount)];

        public float CountRateOf(int trapCount) =>
            CountRateByTrap.Length == 0 ? 1f : CountRateByTrap[Mathf.Clamp(trapCount, 0, CountRateByTrap.Length - 1)];

        // 시작 위험도로 함정 단계 역산 (VirusManager 값을 쓸 때)
        public int TrapCountOf(float danger)
        {
            int tier = 0;
            for (int i = 0; i < StartDangerByTrap.Length; ++i)
                if (danger >= StartDangerByTrap[i]) tier = i;
            return tier;
        }

        public WindowSlot SlotOf(int index) => Windows != null && index >= 0 && index < Windows.Length ? Windows[index] : null;

        // 약점이 같은 몬스터만 (None이면 전부)
        public EnemySpawner.SpawnEntry[] MonstersOf(VaccineType weakness)
        {
            if (Monsters == null) return Array.Empty<EnemySpawner.SpawnEntry>();
            if (weakness == VaccineType.None) return Monsters;

            var result = new List<EnemySpawner.SpawnEntry>();
            foreach (var entry in Monsters)
                if (entry.prefab != null && entry.prefab.Data != null && entry.prefab.Data.Weakness == weakness) result.Add(entry);
            return result.ToArray();
        }
    }
}
