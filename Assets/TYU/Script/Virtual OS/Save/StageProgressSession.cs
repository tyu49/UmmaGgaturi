using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    public static class StageProgressSession
    {
        private static readonly IStageProgressStorage Guest = new GuestStorage();
        private static IStageProgressStorage _current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => _current = null;

        public static void UseGuest() => _current = Guest;
        public static void UseAccount(TextFileStageProgressStorage account) => _current = account;

        public static IStageProgressStorage Resolve(string defaultFileName)
        {
            // 스테이지 씬을 에디터에서 직접 실행하면 기존 저장 방식을 사용한다.
            return _current ?? TextFileStageProgressStorage.CreateDefault(defaultFileName);
        }

        private sealed class GuestStorage : IStageProgressStorage
        {
            public string FilePath => string.Empty;
            public bool Exists() => false;
            public StageProgress Load() => StageProgress.ClearedOrNew;
            public void Save(StageProgress progress) { }
            public void ResetToNew() { }
        }
    }
}
