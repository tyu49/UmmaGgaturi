using System.Collections.Generic;
using TYU.Script.Virtual_OS.DownloadPanel;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Mail
{
    public sealed class MailAttachment : MonoBehaviour
    {
        [SerializeField] private DownloadLoader loader;
        [SerializeField] private DownloadLoaderData attachment;
        [SerializeField] private Text status;

        private string _sizeLabel;

        private void Awake() => _sizeLabel = status.text;
        private void OnEnable() => loader.OnDownloadComplete += CompleteDownload;

        private void OnDisable()
        {
            loader.OnDownloadComplete -= CompleteDownload;
            if (loader.IsShowing)
                CancelDownload();
        }

        public void Download()
        {
            if (loader.IsShowing || attachment == null)
                return;

            status.text = "다운로드 중…";
            loader.Initialize(new List<DownloadLoaderData> { attachment });
        }

        public void CancelDownload()
        {
            loader.CancelDownload();
            status.text = _sizeLabel;
        }

        private void CompleteDownload() => status.text = "다운로드 완료";
    }
}
