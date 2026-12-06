using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class InfectionZonePattern : AbstractMemezPattern
    {
        [SerializeField] private InfectionZone zonePrefab;
        [SerializeField] private EffectPlayer zoneFx; // Nyancat_GlitchZoneFX
        [SerializeField] private float randomOffset = 40f; // 플레이어 위치 기준

        private PoolManager<InfectionZone> _pool;
        private readonly List<InfectionZone> _actives = new();

        public override float Cooldown => Settings.ZoneCooldown;

        public override void Init(MemezPatternRunner runner)
        {
            base.Init(runner);
            if (zonePrefab != null && _pool == null)
                _pool = new PoolManager<InfectionZone>(zonePrefab, 2, runner.ZoneLayer);
        }

        public override bool CanUse() => base.CanUse() && _pool != null && Runner.Player != null;

        protected override void Execute()
        {
            var player = Runner.Player;
            Vector2 pos = (Vector2)player.transform.position + Random.insideUnitCircle * randomOffset;
            if (player.CurRange != null) pos = player.ClampInRect(AbstractAgent.GetWorldRect(player.CurRange), pos);

            var zone = _pool.GetPoolItem();
            _actives.Add(zone);
            zone.Begin(Runner, zoneFx, pos, Despawn);
        }

        private void Despawn(InfectionZone zone)
        {
            _actives.Remove(zone);
            _pool.Return(zone);
        }

        public override void ClearSpawned()
        {
            foreach (var zone in _actives.ToArray())
                if (zone != null) zone.End();
            _actives.Clear();
        }
    }
}
