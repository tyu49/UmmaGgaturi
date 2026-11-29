using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public sealed class DownloadLoader : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI fileNameText;
        [SerializeField] private TextMeshProUGUI downloadNameText;
        [SerializeField] private CanvasGroup group;

        private WaitForSeconds _wait = new WaitForSeconds(0.5f);
        private bool _isFinished;

        public bool IsShowing { get; private set; }

        public event Action OnDownloadComplete;

        private void Awake() => SetVisibility(false);

        public void Initialize(List<DownloadLoaderData> data)
        {
            CancelDownload();
            if (data == null || data.Count == 0)
            {
                OnDownloadComplete?.Invoke();
                return;
            }

            Show();
            StartCoroutine(AnimateDownloads(new List<DownloadLoaderData>(data)));
        }

        public void Show() => SetVisibility(true);

        public void CancelDownload()
        {
            StopAllCoroutines();
            SetVisibility(false);
        }

        private void OnDisable() => CancelDownload();

        private void SetVisibility(bool visible)
        {
            IsShowing = visible;
            if (group == null) return;

            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.alpha = visible ? 1f : 0f;
        }

        private IEnumerator AnimateDownloads(List<DownloadLoaderData> downloads)
        {
            foreach (var data in downloads)
            {
                _isFinished = false;
                fileNameText.SetText(data.DownLoadFile);
                int dotCnt = 0;
                StartCoroutine(DownloadTimer(data.DownLoadTime));
                while (!_isFinished)
                {
                    downloadNameText.SetText(data.DownLoadName);
                    for (int i = 0; i < (dotCnt % 3) + 1; i++)
                    {
                        if (_isFinished) break;
                        downloadNameText.text += ".";
                        yield return _wait;
                    }
                    dotCnt++;
                }
            }

            SetVisibility(false);
            OnDownloadComplete?.Invoke();
        }

        private IEnumerator DownloadTimer(float time)
        {
            yield return new WaitForSeconds(time);
            _isFinished = true;
        }
    }
}
