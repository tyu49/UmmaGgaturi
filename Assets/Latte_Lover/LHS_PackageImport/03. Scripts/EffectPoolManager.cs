using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    public class EffectPoolManager : MonoBehaviour
    {
        public static EffectPoolManager Instance { get; private set; }

        [SerializeField, Min(0)] private int defaultCapacity = 10;
        [SerializeField, Min(1)] private int maxSize = 50;

        [SerializeField] private EffectPlayer[] prewarmEffects;

        private readonly Dictionary<EffectPlayer, ObjectPool<EffectPlayer>> _pools = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            foreach (EffectPlayer prefab in prewarmEffects)
            {
                if (prefab != null && !_pools.ContainsKey(prefab))
                    CreatePool(prefab);
            }
        }

        private ObjectPool<EffectPlayer> CreatePool(EffectPlayer prefab)
        {
            ObjectPool<EffectPlayer> pool = null;

            int capacity = Mathf.Clamp(defaultCapacity, 0, maxSize);

            pool = new ObjectPool<EffectPlayer>(
                createFunc: () =>
                {
                    EffectPlayer effect = Instantiate(prefab, transform);
                    effect.Initialize(item => pool.Release(item));
                    effect.ResetEffect();

                    return effect;
                },
                actionOnGet: null,
                actionOnRelease: effect => effect.ResetEffect(),
                actionOnDestroy: effect => Destroy(effect.gameObject),
                collectionCheck: true,
                defaultCapacity: capacity,
                maxSize: maxSize
            );

            _pools.Add(prefab, pool);

            List<EffectPlayer> prewarmList = new();

            for (int i = 0; i < capacity; i++)
            {
                prewarmList.Add(pool.Get());
            }

            foreach (EffectPlayer effect in prewarmList)
            {
                pool.Release(effect);
            }

            return pool;
        }

        public EffectPlayer Play(
            EffectPlayer prefab,
            Vector3 position,
            Quaternion rotation)
        {
            if (prefab == null) return null;

            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = CreatePool(prefab);
            }

            EffectPlayer effect = pool.Get();
            effect.Play(position, rotation);

            return effect;
        }

        public EffectPlayer Play(EffectPlayer prefab, Vector3 position)
        {
            return Play(prefab, position, Quaternion.identity);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;

            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }

            _pools.Clear();
            Instance = null;
        }
    }
}