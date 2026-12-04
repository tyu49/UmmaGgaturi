using SUNFISHH.Scripts;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Calculator
{
    public class Calculator : AbstractWindow
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private EventChannelSO firstStageEvent;

        protected override void Awake()
        {
            base.Awake();
            firstStageEvent.AddListener<FirstStageBattle>(StartBattle);
            firstStageEvent.AddListener<FirstStageBattleEnd>(EndBattle);
        }
        
        private void OnDestroy()
        {
            firstStageEvent.RemoveListener<FirstStageBattle>(StartBattle);
            firstStageEvent.RemoveListener<FirstStageBattleEnd>(EndBattle);
        }

        private void EndBattle(FirstStageBattleEnd obj)
        {
            group.blocksRaycasts = false;
        }

        private void StartBattle(FirstStageBattle obj)
        {
            OpenCheck(true);
            group.blocksRaycasts = true;
        }
    }
}