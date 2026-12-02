using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SUNFISHH.Scripts.Install
{
    public sealed class InstallProgressLoader : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI fileNameText;
        [SerializeField] private TextMeshProUGUI downloadNameText;
        [SerializeField] private TextMeshProUGUI percentText;
        [SerializeField] private Slider progressBar;
        [SerializeField] private CanvasGroup group;

        public bool IsShowing { get; private set; }

        public event Action OnProgressComplete;

        private void Awake() => SetVisibility(false);

        private void OnDisable() => CancelDownload();

        public void Initialize(List<DownloadLoaderData> data)
        {
            CancelDownload();
            SetVisibility(true);
            StartCoroutine(AnimateProgress(new List<DownloadLoaderData>(data)));
        }

        public void CancelDownload()
        {
            StopAllCoroutines();
            SetProgress(0f);
            SetVisibility(false);
        }

        private void SetVisibility(bool visible)
        {
            IsShowing = visible;
            if (group == null) return;

            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.alpha = visible ? 1f : 0f;
        }

        private void SetProgress(float value)
        {
            if (progressBar != null)
                progressBar.value = value;
            if (percentText != null)
                percentText.SetText($"{Mathf.FloorToInt(value * 100f)}%");
        }

        private IEnumerator AnimateProgress(List<DownloadLoaderData> downloads)
        {
            float total = 0f;
            foreach (var data in downloads)
                total += data.DownLoadTime;

            float elapsed = 0f;
            foreach (var data in downloads)
            {
                fileNameText.SetText(data.DownLoadFile);
                downloadNameText.SetText(data.DownLoadName);

                float end = elapsed + data.DownLoadTime;
                while (elapsed < end)
                {
                    elapsed = Mathf.Min(elapsed + Time.deltaTime, end);
                    SetProgress(elapsed / total);
                    yield return null;
                }
            }

            SetProgress(1f);
            SetVisibility(false);
            OnProgressComplete?.Invoke();
        }
    }
}
