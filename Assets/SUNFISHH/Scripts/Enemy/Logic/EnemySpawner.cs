using System;
using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.Upgrade;
using TYU.Script;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy
{
    public class EnemySpawner : MonoBehaviour
    {
        [Serializable]
        public class SpawnEntry
        {
            public AbstractEnemy prefab;
            [Min(0f)] public float weight = 1f;
            [Min(0)] public int prewarm = 2;
        }
        
        [SerializeField] private SpawnEntry[] enemies;
        
        [SerializeField] private BoxCollider2D windowRange;
        [SerializeField] private Transform spawnParent;
        [SerializeField] private Transform target;
        [SerializeField] private LayerMask rangeLayer;

        [Header("Danger")]
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float maxDanger = 100f;
        [SerializeField, Range(0f, 1f)] private float testDanger01; // VirusManager 없을 때 사용

        [SerializeField] private float maxDamageRate = 1.5f; // 위험도 최대일 때 공격력 배율
        [SerializeField] private float minCoolTimeRate = 0.7f; // 위험도 최대일 때 공격 간격 배율

        [Header("Spawn")]
        [SerializeField] private int startCount = 1;
        [SerializeField] private int maxCount = 20; // 증식 포함 모든 종류 합친 최대 수
        [SerializeField] private int minTargetCount = 1; // 위험도 0일 때 유지할 수
        [SerializeField] private int maxTargetCount = 8; // 위험도 최대일 때 유지할 수
        [SerializeField] private float spawnInterval = 3f; // 위험도 0일 때 간격
        [SerializeField] private float minSpawnInterval = 0.8f; // 위험도 최대일 때 간격
        [SerializeField] private float proliferateOffset = 30f;

        private readonly Dictionary<AbstractEnemy, PoolManager<AbstractEnemy>> _pools = new();
        private readonly List<AbstractEnemy> _alive = new();
        private readonly Dictionary<AbstractEnemy, int> _entryIndex = new();
        private float _nextSpawnTime;
        private PlayerAgent _player;
        private VirusManager _virusManager;
        private VirusDangerController _dangerController;

        private int RangeMask => rangeLayer.value != 0 ? rangeLayer.value : LayerMask.GetMask("Range");

        public float Danger01
        {
            get
            {
                if (_virusManager == null) return testDanger01;
                return maxDanger <= 0f ? 0f : Mathf.Clamp01(_virusManager.GetDanger(dangerSource) / maxDanger);
            }
        }

        public int TargetCount => Mathf.Min(maxCount, Mathf.RoundToInt(Mathf.Lerp(minTargetCount, maxTargetCount, Danger01)));

        private void Start()
        {
            Resolve();
            CreatePools();

            for (int i = 0; i < startCount; ++i) SpawnRandom();
            _nextSpawnTime = Time.time + spawnInterval;
        }

        private void Update()
        {
            if (_player != null && _player.IsDead) return;
            ApplyDanger();
            if (spawnInterval <= 0f || Time.time < _nextSpawnTime) return;

            _nextSpawnTime = Time.time + Mathf.Lerp(spawnInterval, minSpawnInterval, Danger01);
            _alive.RemoveAll(e => e == null);
            if (_alive.Count < TargetCount) SpawnRandom();
        }

        private void ApplyDanger()
        {
            float damageRate = Mathf.Lerp(1f, maxDamageRate, Danger01);
            float coolTimeRate = Mathf.Lerp(1f, minCoolTimeRate, Danger01);
            foreach (var enemy in _alive)
                if (enemy != null) enemy.SetAttackRate(damageRate, coolTimeRate);
        }

        private void Resolve()
        {
            if (windowRange == null)
            {
                foreach (var col in GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if ((RangeMask & (1 << col.gameObject.layer)) == 0) continue;
                    windowRange = col;
                    break;
                }
            }

            if (spawnParent == null && windowRange != null)
                spawnParent = windowRange.transform.parent != null ? windowRange.transform.parent : windowRange.transform;

            if (target == null)
            {
                var player = FindAnyObjectByType<PlayerAgent>();
                if (player != null) target = player.transform;
            }

            if (target != null) _player = target.GetComponent<PlayerAgent>();

            _virusManager = FindAnyObjectByType<VirusManager>();
            _dangerController = FindAnyObjectByType<VirusDangerController>();
        }
        
        private void CreatePools()
        {
            if (enemies == null || spawnParent == null) return;

            foreach (var entry in enemies)
            {
                if (entry == null || entry.prefab == null || _pools.ContainsKey(entry.prefab)) continue;
                
                var pool = new PoolManager<AbstractEnemy>();
                pool.SetPool(entry.prefab, entry.prewarm, spawnParent);
                _pools.Add(entry.prefab, pool);
            }
        }
        
        [ContextMenu("Spawn Random")]
        public AbstractEnemy SpawnRandom()
        {
            int index = PickRandomIndex();
            Debug.Log(index + " 소환됨");
            return index < 0 ? null : SpawnByIndex(index);
        }
        
        public AbstractEnemy SpawnByIndex(int index)
        {
            if (enemies == null || index < 0 || index >= enemies.Length) return null;
            var entry = enemies[index];
            if (entry == null || entry.prefab == null) return null;
            if (entry.prefab.Data == null)
            {
                Debug.LogWarning($"[EnemySpawner] {entry.prefab.name}: EnemyDataSO가 비어있어서 소환 안 함");
                return null;
            }

            _alive.RemoveAll(e => e == null);
            if (_alive.Count >= maxCount) return null;
            if (entry.prefab.Data.MaxCount > 0 && CountAlive(entry.prefab.Data) >= entry.prefab.Data.MaxCount) return null;

            if (windowRange == null || spawnParent == null)
            {
                Debug.LogWarning($"[EnemySpawner] {name}: 창 Range를 못 찾음");
                return null;
            }

            if (!_pools.TryGetValue(entry.prefab, out var pool))
            {
                pool = new PoolManager<AbstractEnemy>();
                pool.SetPool(entry.prefab, 0, spawnParent); // [수정] 프리팹만 등록 (미리 생성 X)
                _pools.Add(entry.prefab, pool);
            }

            // [삭제] pool.SetPool(entry.prefab, entry.prewarm, spawnParent);  <- 소환할 때마다 호출돼서 오브젝트가 계속 늘어남
            var enemy = pool.GetPoolItem();
            enemy.gameObject.SetActive(true); // [추가] PoolManager.GetPoolItem은 꺼진 채로 돌려줌 -> 이게 소환 안 되던 원인
            enemy.transform.SetParent(spawnParent, false);
            enemy.SetDespawnHandler(pool.Return);   
            enemy.Init(windowRange, target);
            enemy.SetPosition(enemy.RandomPointInRange());

            enemy.BindTarget(_player);
            enemy.Died -= OnEnemyDied;
            enemy.Died += OnEnemyDied;
            enemy.ProliferateRequested -= OnProliferateRequested;
            enemy.ProliferateRequested += OnProliferateRequested;
            if (_dangerController != null) _dangerController.Watch(enemy);
            _alive.Add(enemy);
            _entryIndex[enemy] = index;
            return enemy;
        }

        private int CountAlive(EnemyDataSO data)
        {
            int count = 0;
            foreach (var e in _alive)
                if (e != null && e.Data == data) count++;
            return count;
        }

        // 같은 종류를 원본 근처에 1마리 추가
        private void OnProliferateRequested(AbstractEnemy origin)
        {
            if (_player != null && _player.IsDead) return;
            if (!_entryIndex.TryGetValue(origin, out int index)) return;
            if (origin.IsDead) _alive.Remove(origin); // 사망 분열은 자기 자리 비우고 계산

            var clone = SpawnByIndex(index);
            if (clone == null) return;

            Vector2 pos = (Vector2)origin.transform.position + UnityEngine.Random.insideUnitCircle * proliferateOffset;
            clone.SetPosition(clone.ClampInRange(pos));
        }

        private int PickRandomIndex()
        {
            if (enemies == null || enemies.Length == 0) return -1;

            float total = 0f;
            foreach (var e in enemies)
                if (e != null && e.prefab != null) total += e.weight;

            if (total <= 0f) return -1;

            float pick = UnityEngine.Random.value * total;
            for (int i = 0; i < enemies.Length; ++i)
            {
                var e = enemies[i];
                if (e == null || e.prefab == null || e.weight <= 0f) continue;
                pick -= e.weight;
                if (pick <= 0f) return i;
            }

            // 부동소수 오차로 끝까지 온 경우 마지막 유효 항목
            for (int i = enemies.Length - 1; i >= 0; --i)
                if (enemies[i] != null && enemies[i].prefab != null && enemies[i].weight > 0f) return i;
            return -1;
        }

        private void OnEnemyDied(AbstractEnemy enemy)
        {
            enemy.Died -= OnEnemyDied;
            enemy.ProliferateRequested -= OnProliferateRequested;
            enemy.UnbindTarget(_player);
            _alive.Remove(enemy);
            _entryIndex.Remove(enemy);
            if (enemy.KilledByPlayer) EventBus<EnemyKilledEvent>.Publish(new EnemyKilledEvent(enemy));
        }
    }
}
