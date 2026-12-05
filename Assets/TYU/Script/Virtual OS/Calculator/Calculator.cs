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
            if (obj.Battle.Includes(this))
                group.blocksRaycasts = false;
        }

        private void StartBattle(FirstStageBattle obj)
        {
            if (obj.Includes(this))
                group.blocksRaycasts = true;
        }
    }
}
