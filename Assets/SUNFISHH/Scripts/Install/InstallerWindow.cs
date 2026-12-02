using System.Collections;
using System.Collections.Generic;
using TYU.Script;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.DownloadPanel;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Install
{
    public class InstallerWindow : AbstractErrorChecker
    {
        [SerializeField] private InstallProgressLoader loader;
        [SerializeField] private GameObject completePanel;
        [SerializeField] private float completeShowTime = 2f;
        [SerializeField] private List<InstallOption> options;

        private bool _isCompleting;

        private bool IsInstalling => loader.IsShowing || _isCompleting;
        protected override bool CanDrag => !IsInstalling;

        protected override void Awake()
        {
            base.Awake();
            loader.OnProgressComplete += HandleProgressComplete;
            completePanel.SetActive(false);
        }

        private void OnDestroy() => loader.OnProgressComplete -= HandleProgressComplete;

        public override void StartDownload()
        {
            if (IsInstalling) return;

            var downloads = new List<DownloadLoaderData>();
            foreach (var checker in GetEnabledCheckers())
            {
                if (checker.GetDownloadLoaderData(out var data) && data != null && data.IsUsing)
                    downloads.Add(data);
            }

            GetDataFromCheckers();
            loader.Initialize(downloads);
        }

        public void CancelInstall()
        {
            if (_isCompleting) return;
            loader.CancelDownload();
        }

        // 설치 중엔 닫지 않고 옵션 화면으로 복귀
        public override void CloseWindow()
        {
            if (_isCompleting) return;
            if (loader.IsShowing)
            {
                CancelInstall();
                return;
            }
            base.CloseWindow();
        }

        private void HandleProgressComplete() => StartCoroutine(CompleteRoutine());

        private IEnumerator CompleteRoutine()
        {
            _isCompleting = true;
            ApplyDanger();
            completePanel.SetActive(true);

            yield return new WaitForSeconds(completeShowTime);

            EventBus<MakeNewApp>.Publish(new MakeNewApp(downloadApp));
            IndividualEventBus<ApplicationSO>.Publish(downloadApp);
            IndividualEventBus<VirusEnum>.Publish(VirusEnum.MEMEZ);
            Destroy(gameObject);
        }

        private void ApplyDanger()
        {
            var dangers = new Dictionary<VirusEnum, float>();
            foreach (var option in options)
            {
                float danger = option.GetDanger();
                if (danger <= 0f) continue;
                dangers[option.VirusType] = dangers.GetValueOrDefault(option.VirusType) + danger;
            }

            foreach (var pair in dangers)
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(pair.Key, pair.Value));
        }
    }
}
