using System.Collections.Generic;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class BananaPattern : AbstractBonziPattern
    {
        [SerializeField] private Projectile bananaPrefab;
        [SerializeField] private int prewarm = 6;
        [SerializeField] private LayerMask whatIsPlayer = 1 << 5;

        private PoolManager<Projectile> _pool;
        private readonly List<Projectile> _actives = new();

        public override float Cooldown => Settings.BananaCooldown;

        public override void Init(BonziPatternRunner runner)
        {
            base.Init(runner);
            if (bananaPrefab != null && _pool == null)
                _pool = new PoolManager<Projectile>(bananaPrefab, prewarm, runner.ShotLayer);
        }

        public override bool CanUse() =>
            base.CanUse() && _pool != null && Runner.Boss != null && !Runner.Boss.IsJumping
            && Runner.Player != null && !Runner.Player.IsDead;

        protected override void Execute()
        {
            ThrowSingleBanana();
        }

        /// <summary>
        /// 플레이어 방향으로 바나나 1발을 투척합니다. 기본 패턴과 창 점프 중 3회 분할 투척이 공용으로 사용합니다.
        /// </summary>
        public bool ThrowSingleBanana()
        {
            if (_pool == null || Runner == null || Runner.Boss == null || Runner.Boss.IsDead
                || Runner.Player == null || Runner.Player.IsDead)
                return false;

            Vector2 from = Runner.Boss.transform.position;
            Vector2 to = (Vector2)Runner.Player.transform.position - from;
            Vector2 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.left;

            var shot = _pool.GetPoolItem();
            shot.transform.SetAsLastSibling();
            shot.transform.position = new Vector3(from.x, from.y, shot.transform.position.z);
            shot.SetDespawnHandler(Despawn);
            _actives.Add(shot);

            int damage = Mathf.Max(1, Mathf.RoundToInt(Settings.BananaDamage * Runner.DamageRate));
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            shot.Fire(dir * Settings.BananaSpeed, float.PositiveInfinity, damage, Settings.BananaRadius, whatIsPlayer,
                VaccineType.None, screen, true, Runner.Boss.Data);
            SoundManager.Play(SoundType.BananaThrow);
            return true;
        }

        private void Despawn(Projectile shot)
        {
            _actives.Remove(shot);
            _pool.Return(shot);
        }

        public override void ClearSpawned()
        {
            foreach (var shot in _actives.ToArray())
                if (shot != null) shot.Despawn();
            _actives.Clear();
        }
    }
}
