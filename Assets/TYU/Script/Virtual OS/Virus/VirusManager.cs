using System;
using System.Collections.Generic;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus
{
    public class VirusManager : MonoSingleton<VirusManager>
    {
        [SerializeField] private List<AbstractVirus> viruses;
        
        private Dictionary<VirusEnum, float> _virusDangerCount = new();
        
        private void Awake()
        {
            
            if (!MakeSingleton()) return;
            foreach (VirusEnum type in Enum.GetValues(typeof(VirusEnum)))
            {
                _virusDangerCount.TryAdd(type, 0);
            }
            EventBus<ChangeVirusDanger>.Subscribe(IncreaseVirusDanger);
            EventBus<ChangeVirusDangerPercentage>.Subscribe(IncreaseVirusDangerPercentage);
        }

        protected override void OnDestroy()
        {
            EventBus<ChangeVirusDanger>.Unsubscribe(IncreaseVirusDanger);
            EventBus<ChangeVirusDangerPercentage>.Unsubscribe(IncreaseVirusDangerPercentage);
            base.OnDestroy();
        }

        private void IncreaseVirusDanger(ChangeVirusDanger data)
        {
            if (!_virusDangerCount.ContainsKey(data.Key)) return;
            _virusDangerCount[data.Key] += data.Value;
        }

        private void IncreaseVirusDangerPercentage(ChangeVirusDangerPercentage data)
        {
            if (!_virusDangerCount.ContainsKey(data.Key)) return;
            _virusDangerCount[data.Key] += _virusDangerCount[data.Key] * (data.Value / 100);
        }
        public float GetVirusDanger(VirusEnum type)
        {
            return _virusDangerCount.GetValueOrDefault(type, 0f);
        }

        public void ResetVirusDanger(VirusEnum type)
        {
            if (_virusDangerCount.ContainsKey(type))
                _virusDangerCount[type] = 0f;
        }

        public void ResetAllVirusDanger()
        {
            var keys = new List<VirusEnum>(_virusDangerCount.Keys);
            for (int i = 0; i < keys.Count; i++)
                _virusDangerCount[keys[i]] = 0f;
        }
        
        
    }

    public class ChangeVirusDangerPercentage
    {
        public ChangeVirusDangerPercentage(VirusEnum key, float value)
        {
            Key = key;
            Value = value;
        }
        public VirusEnum Key { get; private set; }
        public float Value { get; private set; }
    }
    public class ChangeVirusDanger
    {
        public ChangeVirusDanger(VirusEnum key, float value)
        {
            Key = key;
            Value = value;
        }
        public VirusEnum Key { get; private set; }
        public float Value { get; private set; }
    }
}
