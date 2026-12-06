namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 스테이지 진행도 저장 값입니다. txt 파일에는 이 열거형의 정수 값(0~3)만 기록됩니다.
    /// </summary>
    public enum StageProgress
    {
        /// <summary>클리어 완료 또는 새로하기(초기화) 상태</summary>
        ClearedOrNew = 0,

        /// <summary>처음 시작 (1스테이지)</summary>
        Stage1 = 1,

        /// <summary>1스테이지 종료 후 2스테이지 진입 직후</summary>
        Stage2 = 2,

        /// <summary>2스테이지 종료 후 마지막 스테이지 진입 직후</summary>
        FinalStage = 3
    }

    public static class StageProgressUtility
    {
        public const int MinValue = (int)StageProgress.ClearedOrNew;
        public const int MaxValue = (int)StageProgress.FinalStage;

        public static bool TryFromInt(int raw, out StageProgress progress)
        {
            if (raw >= MinValue && raw <= MaxValue)
            {
                progress = (StageProgress)raw;
                return true;
            }

            progress = StageProgress.ClearedOrNew;
            return false;
        }
    }
}
