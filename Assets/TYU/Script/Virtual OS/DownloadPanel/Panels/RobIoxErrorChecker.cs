using System;
using System.Collections.Generic;
using TMPro;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace TYU.Script.Virtual_OS.DownloadPanel.Panels
{
    public class RobIoxErrorChecker : AbstractErrorChecker
    {
        [SerializeField] private DownloadLoader loader;
        public override void StartDownload()
        {
            GetDataFromCheckers();
            foreach (var virus in _viruses)
            {
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(VirusEnum.MEMEZ, 15));
            }
            IndividualEventBus<VirusEnum>.Publish(VirusEnum.MEMEZ);
            Destroy(gameObject);
        }

        private void Start()
        {
            loader.OnDownloadComplete += StartDownload;
        }

        private void OnDestroy()
        {
            loader.OnDownloadComplete -= StartDownload;
        }
    }
}