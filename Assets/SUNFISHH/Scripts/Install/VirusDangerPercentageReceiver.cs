using TYU.Script;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    public class VirusDangerPercentageReceiver : MonoBehaviour
    {
        private void OnEnable() => EventBus<ChangeVirusDangerPercentage>.Subscribe(IncreaseVirusDangerPercentage);
        private void OnDisable() => EventBus<ChangeVirusDangerPercentage>.Unsubscribe(IncreaseVirusDangerPercentage);

        private void IncreaseVirusDangerPercentage(ChangeVirusDangerPercentage data)
        {
            var manager = VirusManager.Instance;
            if (manager == null) return;

            float amount = manager.GetVirusDanger(data.Key) * (data.Value / 100f);
            EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(data.Key, amount));
        }
    }
}
