using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.System
{
    public class VirusDangerController : MonoBehaviour
    {
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float maxDanger = 100f;

        [Header("Amount")]
        [SerializeField] private float timeInterval = 5f;
        [SerializeField] private float timeDanger = 1f;
        [SerializeField] private float neglectTime = 10f;
        [SerializeField] private float neglectDanger = 3f;
        [SerializeField] private float hitDanger = 1f;
        [SerializeField] private float killDanger = -2f;

        private readonly List<AbstractEnemy> _neglected = new();
        private VirusManager _manager;
        private PlayerAgent _player;
        private int _lastStability;
        private float _nextTime;

        private void Start()
        {
            _manager = FindAnyObjectByType<VirusManager>();
            _player = FindAnyObjectByType<PlayerAgent>();
            _nextTime = Time.time + timeInterval;

            if (_player == null) return;
            _lastStability = _player.Stability.CurStability;
            _player.Stability.OnStabilityChanged += HandleStabilityChanged;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.Stability.OnStabilityChanged -= HandleStabilityChanged;
        }

        private void Update()
        {
            if (_player == null || _player.IsDead) return;

            if (Time.time >= _nextTime)
            {
                _nextTime += timeInterval;
                AddDanger(timeDanger);
            }

            for (int i = _neglected.Count - 1; i >= 0; --i)
            {
                var enemy = _neglected[i];
                if (enemy != null && Time.time < enemy.SpawnTime + neglectTime) continue;

                _neglected.RemoveAt(i);
                if (enemy != null) AddDanger(neglectDanger);
            }
        }

        public void Watch(AbstractEnemy enemy)
        {
            enemy.Died -= HandleEnemyDied;
            enemy.Died += HandleEnemyDied;
            if (!_neglected.Contains(enemy)) _neglected.Add(enemy);
        }

        public void AddDanger(float amount)
        {
            if (_manager != null) _manager.AddDanger(dangerSource, amount, maxDanger);
        }

        private void HandleEnemyDied(AbstractEnemy enemy)
        {
            enemy.Died -= HandleEnemyDied;
            _neglected.Remove(enemy);
            if (enemy.KilledByPlayer) AddDanger(killDanger);
        }

        private void HandleStabilityChanged(int current, int max)
        {
            if (current < _lastStability) AddDanger(hitDanger);
            _lastStability = current;
        }

        [ContextMenu("Danger +10")]
        private void TestDanger() => AddDanger(10f);
    }
}
