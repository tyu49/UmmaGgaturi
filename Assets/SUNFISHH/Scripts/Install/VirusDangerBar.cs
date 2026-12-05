using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.UI;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    public class VirusDangerBar : StatusBar
    {
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float maxDanger = 100f;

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
            base.Start();
        }
    }
}
