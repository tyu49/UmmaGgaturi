using UnityEngine;

namespace SUNFISHH.Scripts.System
{
    // 히트스톱과 일시정지(패배)가 timeScale을 서로 덮어쓰지 않게 관리
    public static class TimeController
    {
        private static int _hitStopCount;
        public static bool IsPaused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _hitStopCount = 0;
            IsPaused = false;
        }

        public static void SetPaused(bool paused)
        {
            IsPaused = paused;
            Apply();
        }

        public static void PushHitStop()
        {
            _hitStopCount++;
            Apply();
        }

        public static void PopHitStop()
        {
            _hitStopCount = Mathf.Max(0, _hitStopCount - 1);
            Apply();
        }

        private static void Apply()
        {
            Time.timeScale = IsPaused || _hitStopCount > 0 ? 0f : 1f;
        }
    }
}
