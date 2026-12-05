using System;
using TYU.Script;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.System
{
    public static class VirusDangerExtension
    {
        private static readonly VirusEnum[] Types = (VirusEnum[])Enum.GetValues(typeof(VirusEnum));
        
        public static float GetDanger(this VirusManager manager, VirusEnum source)
        {
            float danger = 0f;
            foreach (var type in Types)
                if (type != VirusEnum.None && (source & type) == type) danger += manager.GetVirusDanger(type);
            return danger;
        }

        public static void AddDanger(this VirusManager manager, VirusEnum source, float amount, float max)
        {
            foreach (var type in Types)
            {
                if (type == VirusEnum.None || (source & type) != type) continue;

                float current = manager.GetVirusDanger(type);
                float next = Mathf.Clamp(current + amount, 0f, max);
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(type, next - current));
                return;
            }
        }
    }
}
