using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Sound;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    // 패턴 5 소환: 보스가 있는 창의 EnemySpawner로 (그 창 몬스터가 적을 때만)
    public class SummonPattern : AbstractMemezPattern
    {
        public override float Cooldown => Settings.SummonCooldown;

        protected override void Execute()
        {
            var spawner = Runner.SpawnerOf(Runner.Boss.Range);
            if (spawner == null || !spawner.isActiveAndEnabled) return;
            if (AliveCount(spawner) >= Settings.SummonMaxAliveOf(Runner.Danger)) return;

            if (spawner.SpawnRandomApart(Settings.SummonMinDistance) != null)
                SoundManager.Play(SoundType.BossSummon);
        }

        private static int AliveCount(EnemySpawner spawner)
        {
            int count = 0;
            foreach (var enemy in spawner.Alive)
                if (enemy != null && !enemy.IsDead) count++;
            return count;
        }

        public override void ClearSpawned()
        {
            if (Runner == null) return;
            foreach (var spawner in Runner.Spawners)
                if (spawner != null) spawner.StopAndClear();
        }
    }
}
