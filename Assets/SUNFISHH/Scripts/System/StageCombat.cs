using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.UI;
using TYU.Script;
using UnityEngine;

namespace SUNFISHH.Scripts.System
{
    public class StageCombat : MonoBehaviour
    {
        [SerializeField] private int stage = 1;
        [SerializeField] private AbstractEnemy boss;

        private PlayerAgent _player;
        private bool _ended;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerAgent>();
            if (_player != null) _player.Stability.OnDead += HandlePlayerDead;
            if (boss != null) SetBoss(boss);
        }

        private void OnDestroy()
        {
            if (_player != null) _player.Stability.OnDead -= HandlePlayerDead;
            if (boss != null) boss.Died -= HandleBossDied;
        }

        // 보스 등장 시 호출
        public void SetBoss(AbstractEnemy newBoss)
        {
            if (boss != null) boss.Died -= HandleBossDied;
            boss = newBoss;
            boss.Died += HandleBossDied;

            var bar = FindAnyObjectByType<BossHpBar>();
            if (bar != null) bar.SetBoss(boss);
        }

        private void HandleBossDied(AbstractEnemy enemy) => End(true);

        private void HandlePlayerDead() => End(false);

        private void End(bool isClear)
        {
            if (_ended) return;
            _ended = true;
            EventBus<CombatEndEvent>.Publish(new CombatEndEvent(stage, isClear));
        }

        [ContextMenu("Test Clear")]
        private void TestClear() => End(true);
    }
}
