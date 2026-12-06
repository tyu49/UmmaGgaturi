using System.Collections.Generic;
using SUNFISHH.Scripts.Sound;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace TYU.Script.Virtual_OS.DownloadPanel.Panels
{
    public class RobIoxErrorChecker : AbstractErrorChecker
    {
        [SerializeField] private DownloadLoader loader;
        [SerializeField] private bool openOnSceneLoad;

        protected override bool CanDrag => loader == null || !loader.IsShowing;

        protected override void Awake()
        {
            base.Awake();
            if (openOnSceneLoad)
                OpenCheck(true);
            if (loader != null)
                loader.OnDownloadComplete += CompleteDownload;
        }

        public override void StartDownload()
        {
            if (loader == null || loader.IsShowing) return;

            var downloads = new List<DownloadLoaderData>();
            foreach (var checker in GetEnabledCheckers())
            {
                if (checker.GetDownloadLoaderData(out var data) && data != null && data.IsUsing)
                    downloads.Add(data);
            }

            GetDataFromCheckers();
            loader.Initialize(downloads, showCompletion: true);
        }

        public override void OnClose()
        {
            if (loader != null)
                loader.CancelDownload();

            base.OnClose();
        }

        public void CancelInstallation()
        {
            if (loader != null && loader.IsShowing)
            {
                loader.CancelDownload();
                return;
            }

            CloseWindow();
        }

        private void CompleteDownload()
        {
            SoundManager.Play(SoundType.InstallComplete);
            foreach (var virus in _viruses)
            {
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(VirusEnum.MEMEZ, 15));
            }
            if (downloadApp != null)
                EventBus<MakeNewApp>.Publish(new MakeNewApp(downloadApp, openAfterInstall: true));
            IndividualEventBus<VirusEnum>.Publish(VirusEnum.MEMEZ);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (loader != null)
                loader.OnDownloadComplete -= CompleteDownload;
        }
    }
}
