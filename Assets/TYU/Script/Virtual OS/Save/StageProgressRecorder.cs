using SUNFISHH.Scripts.System;
using TYU.Script.Virtual_OS.GgaturiTok.Stage4;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Save
{
    /// <summary>
    /// 스테이지 씬 진입 시 해당 진행도를 txt 파일에 기록하고,
    /// 스테이지 클리어/복구 완료 시 다음 진행도 또는 0(클리어 초기화)을 자동 저장합니다.
    /// </summary>
    public sealed class StageProgressRecorder : MonoBehaviour
    {
        [Header("Storage")]
        [SerializeField] private string saveFileName = TextFileStageProgressStorage.DefaultFileName;

        [Header("On Scene Enter")]
        [SerializeField] private bool saveOnEnter = true;
        [SerializeField] private StageProgress progressOnEnter = StageProgress.Stage1;

        [Header("On Clear Events")]
        [Tooltip("1스테이지(CombatEndEvent.Stage == 1) 클리어 시 2(Stage2)를 저장합니다.")]
        [SerializeField] private bool saveStage2OnStage1Clear;

        [Tooltip("2스테이지(CombatEndEvent.Stage == 2) 클리어 시 3(FinalStage)을 저장합니다.")]
        [SerializeField] private bool saveFinalStageOnStage2Clear;

        [Tooltip("마지막 스테이지 복구 대화(Stage4RecoveryCompleted)가 끝난 뒤 0(ClearedOrNew)을 저장합니다.")]
        [SerializeField] private bool resetToZeroOnStage4Recovery;

        private IStageProgressStorage _storage;

        public IStageProgressStorage Storage => _storage ??= TextFileStageProgressStorage.CreateDefault(saveFileName);

        public void InjectStorage(IStageProgressStorage storage)
        {
            _storage = storage;
        }

        private void OnEnable()
        {
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
            EventBus<Stage4RecoveryCompleted>.Subscribe(OnStage4RecoveryCompleted);
        }

        private void OnDisable()
        {
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            EventBus<Stage4RecoveryCompleted>.Unsubscribe(OnStage4RecoveryCompleted);
        }

        private void Start()
        {
            if (saveOnEnter)
                Storage.Save(progressOnEnter);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (result == null || !result.IsClear)
                return;

            if (saveStage2OnStage1Clear && result.Stage == 1)
                Storage.Save(StageProgress.Stage2);
            else if (saveFinalStageOnStage2Clear && result.Stage == 2)
                Storage.Save(StageProgress.FinalStage);
        }

        private void OnStage4RecoveryCompleted(Stage4RecoveryCompleted _)
        {
            if (resetToZeroOnStage4Recovery)
                Storage.Save(StageProgress.ClearedOrNew);
        }
    }
}
