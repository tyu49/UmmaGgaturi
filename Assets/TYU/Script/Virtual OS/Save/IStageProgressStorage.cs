namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 스테이지 진행도 영속 저장소 추상화 인터페이스입니다.
    /// </summary>
    public interface IStageProgressStorage
    {
        string FilePath { get; }
        bool Exists();
        StageProgress Load();
        void Save(StageProgress progress);
        void ResetToNew();
    }
}
