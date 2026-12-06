using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public abstract class AbstractMemezPattern : MonoBehaviour
    {
        [SerializeField, Range(1, 4)] private int minPhase = 1; // 이 페이즈부터 사용

        private float _readyTime;

        protected MemezPatternRunner Runner { get; private set; }
        protected MemezPatternSettingsSO Settings => Runner.Settings;

        public abstract float Cooldown { get; }

        public virtual void Init(MemezPatternRunner runner)
        {
            Runner = runner;
            _readyTime = Time.time;
        }

        public virtual bool CanUse() => Runner != null && Runner.Phase >= minPhase && Time.time >= _readyTime;

        public void Use()
        {
            _readyTime = Time.time + Cooldown * Runner.CooldownRate;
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
