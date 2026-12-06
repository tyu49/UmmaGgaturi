using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public abstract class AbstractBonziPattern : MonoBehaviour
    {
        [SerializeField] private Sprite pose; // 사용 시 보스 표정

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

        // 진행 중인 공격 중단
        public virtual void Stop()
        {
            StopAllCoroutines();
        }

        // 남아있는 생성물 제거
        public virtual void ClearSpawned() { }
    }
}
