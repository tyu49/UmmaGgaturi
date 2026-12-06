using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public abstract class AbstractBonziPattern : MonoBehaviour
    {
        [SerializeField] private Sprite pose;

        private float _readyTime;

        protected BonziPatternRunner Runner { get; private set; }
        protected BonziPatternSettingsSO Settings => Runner.Settings;

        public abstract float Cooldown { get; }

        public virtual void Init(BonziPatternRunner runner)
        {
            Runner = runner;
            _readyTime = Time.time;
        }

        public virtual bool CanUse() => Runner != null && Time.time >= _readyTime;

        public void Use()
        {
            _readyTime = Time.time + Cooldown * Runner.CooldownRate;
            Runner.Boss.ShowPose(pose);
            Execute();
        }

        protected abstract void Execute();

        public virtual void Stop()
        {
            StopAllCoroutines();
        }

        public virtual void ClearSpawned() { }
    }
}
