using System;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts
{
    // 전투 창. 플레이어 패배 처리 담당
    public class BattleWindow : AbstractWindow
    {
        [Header("Battle Settings")]
        [SerializeField] private PlayerAgent player;
        [SerializeField] private GameObject defeatPanel;

        public event Action Defeated;
        private EnemySpawner[] _spawners;

        protected override void Awake()
        {
            base.Awake();
            if (player == null) player = GetComponentInChildren<PlayerAgent>(true);
            _spawners = GetComponentsInChildren<EnemySpawner>(true);
            if (defeatPanel != null) defeatPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (player != null) player.Defeated += HandleDefeated;
        }

        private void OnDisable()
        {
            if (player != null) player.Defeated -= HandleDefeated;
        }

        private void HandleDefeated()
        {
            foreach (var spawner in _spawners)
                spawner.enabled = false;

            if (defeatPanel != null)
            {
                defeatPanel.SetActive(true);
                defeatPanel.transform.SetAsLastSibling();
            }

            TimeController.SetPaused(true);
            Defeated?.Invoke();
            Debug.Log("패배");
        }
    }
}
