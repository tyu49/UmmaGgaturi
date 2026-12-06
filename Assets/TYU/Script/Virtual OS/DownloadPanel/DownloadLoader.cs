using System;
using System.Collections;
using System.Collections.Generic;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public sealed class DownloadLoader : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI fileNameText;
        [SerializeField] private TextMeshProUGUI downloadNameText;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image progressFill;
        [SerializeField] private TextMeshProUGUI progressPercent;
        [SerializeField] private CanvasGroup blockedOptions;

        private bool _optionsWereInteractable;
        private bool _optionsBlockedRaycasts;

        public bool IsShowing { get; private set; }

        public event Action OnDownloadComplete;

        private void Awake() => SetVisibility(false);

        public void Initialize(List<DownloadLoaderData> data, bool showCompletion = false)
        {
            CancelDownload();
            if ((data == null || data.Count == 0) && !showCompletion)
            {
                OnDownloadComplete?.Invoke();
                return;
            }

            Show();
            var downloads = data != null ? new List<DownloadLoaderData>(data) : new List<DownloadLoaderData>();
            StartCoroutine(AnimateDownloads(downloads, showCompletion));
        }

        public void Show() => SetVisibility(true);

        public void CancelDownload()
        {
            StopAllCoroutines();
            SetProgress(0f);
            SetVisibility(false);
        }

        private void OnDisable() => CancelDownload();

        private void SetVisibility(bool visible)
        {
            if (blockedOptions != null && IsShowing != visible)
            {
                if (visible)
                {
                    _optionsWereInteractable = blockedOptions.interactable;
                    _optionsBlockedRaycasts = blockedOptions.blocksRaycasts;
                    blockedOptions.interactable = false;
                    blockedOptions.blocksRaycasts = false;
                }
                else
                {
                    blockedOptions.interactable = _optionsWereInteractable;
                    blockedOptions.blocksRaycasts = _optionsBlockedRaycasts;
                }
            }

            IsShowing = visible;
            if (group == null) return;

            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.alpha = visible ? 1f : 0f;
        }

        private IEnumerator AnimateDownloads(List<DownloadLoaderData> downloads, bool showCompletion)
        {
            float totalSeconds = 0f;
            foreach (var data in downloads)
                totalSeconds += Mathf.Max(0f, data.DownLoadTime);

            float completedSeconds = 0f;
            foreach (var data in downloads)
            {
                fileNameText.SetText(data.DownLoadFile);
                float duration = Mathf.Max(0f, data.DownLoadTime);
                int lastDotCount = 0;
                for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
                {
                    int dots = 1 + Mathf.FloorToInt(elapsed * 2f) % 3;
                    if (dots != lastDotCount)
                    {
                        downloadNameText.SetText(data.DownLoadName + new string('.', dots));
                        lastDotCount = dots;
                    }
                    SetProgress((completedSeconds + elapsed) / totalSeconds);
                    yield return null;
                }
                completedSeconds += duration;
            }

            SetProgress(1f);
            if (totalSeconds > 0f)
                SoundManager.Play(SoundType.DownloadComplete);
            if (showCompletion)
            {
                fileNameText.SetText("설치가 완료되었습니다.");
                downloadNameText.SetText("설치된 프로그램을 실행합니다.");
                yield return new WaitForSeconds(2f);
            }

            SetVisibility(false);
            OnDownloadComplete?.Invoke();
        }

        private void SetProgress(float value)
        {
            if (progressFill != null)
                progressFill.fillAmount = value;
            if (progressPercent != null)
                progressPercent.SetText("{0}%", (float)Mathf.FloorToInt(value * 100f));
        }
    }
}
