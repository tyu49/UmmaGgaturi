namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 각 스테이지가 전투 패배 시 자신의 전투 정리 및 체크포인트 복원을 다형성으로 구현하는 계약입니다.
    /// </summary>
    public interface IStageDefeatHandler
    {
        int StageNumber { get; }
        bool CanHandleDefeat { get; }

        /// <summary>
        /// 패배 확정 직후 호출됩니다. 플레이어·보스·추가 피격 등을 즉시 정지합니다.
        /// </summary>
        void OnDefeatStarted();

        /// <summary>
        /// 화면이 완전히 검은색으로 가려진 상태에서 호출됩니다.
        /// 전투를 정리하고 해당 스테이지의 전투 전 일반 배경화면 상태로 복원합니다.
        /// </summary>
        void RestorePreBattleState();
    }

    /// <summary>
    /// 패배 암전 및 배경화면 복원이 끝난 뒤 발행되는 이벤트입니다.
    /// </summary>
    public sealed class CombatDefeatRecoveredEvent
    {
        public CombatDefeatRecoveredEvent(int stage) => Stage = stage;
        public int Stage { get; }
    }
}
