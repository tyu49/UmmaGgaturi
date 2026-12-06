using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Application
{
    public class FirstStageApps : Application
    {
        [SerializeField] private EventChannelSO channel;

        public override void Initialize(ApplicationSO data, AppPoint point, ApplicationManager manager)
        {
            base.Initialize(data, point, manager);
            channel.AddListener<FirstStageBattle>(BattleStart);
        }

        private void BattleStart(FirstStageBattle data)
        {
            Open();
        }

        protected override void OnDestroy()
        {
            if (channel != null)
                channel.RemoveListener<FirstStageBattle>(BattleStart);
            base.OnDestroy();
        }
    }
}