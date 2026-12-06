using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Stage;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.UI;
using TMPro;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    public class VirusDangerBar : StatusBar
    {
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float maxDanger = 100f;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private string labelFormat = "{0} 감염도";

        private VirusManager _manager;
        private EnemySpawner _spawner;

        protected override float Ratio
        {
            get
            {
                if (_manager == null) return _spawner == null ? 0f : _spawner.Danger01;
                return maxDanger <= 0f ? 0f : Mathf.Clamp01(_manager.GetDanger(dangerSource) / maxDanger);
            }
        }

        protected override void Start()
        {
            _manager = FindAnyObjectByType<VirusManager>();
            _spawner = FindAnyObjectByType<EnemySpawner>();
            var flow = FindAnyObjectByType<StageFlow>();
            if (flow != null) dangerSource = flow.DangerSource;
            if (label != null) label.SetText(string.Format(labelFormat, VirusName(dangerSource)));
            base.Start();
        }

        private static string VirusName(VirusEnum virus) => virus switch
        {
            VirusEnum.MEMEZ => "MEMZ",
            VirusEnum.BonziBuddy => "BonziBUDDY",
            _ => virus.ToString()
        };
    }
}
