using System;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Sound;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Mail
{

    public class BonziSeq
    {
        
    }
    public sealed class ViewerSequence : MonoBehaviour
    {
        private const float DownloadSeconds = 6f;
        private const float FileSizeGb = 1.94f;

        [SerializeField] private ViewerSequenceWindow downloadConfirm;
        [SerializeField] private ViewerSequenceWindow downloadProgress;
        [SerializeField] private ViewerSequenceWindow downloadComplete;
        [SerializeField] private ViewerSequenceWindow installer;
        [SerializeField] private Slider progressBar;
        [SerializeField] private TMP_Text progressPercent;
        [SerializeField] private TMP_Text remainingTime;
        [SerializeField] private UnityEvent onInstalled = new();

        private ViewerSequenceWindow _currentWindow;
        private double _downloadStartedAt;

        public bool IsInstalled { get; private set; }

        private void OnDisable() => StopSequence();

        private void OnDestroy()
        {
            
            EventBus<BonziSeq>.Unsubscribe(OpenSequence);
        }

        private void Awake()
        {
            EventBus<BonziSeq>.Subscribe(OpenSequence);
        }

        public void OpenSequence(BonziSeq dd)
        {
            if (IsInstalled || !UnityEngine.Application.isPlaying || !isActiveAndEnabled)
                return;

            if (_currentWindow == null)
                ShowWindow(downloadConfirm);
            else
                transform.SetAsLastSibling();
        }

        public void StartDownload()
        {
            if (_currentWindow != downloadConfirm || !ShowWindow(downloadProgress))
                return;

            _downloadStartedAt = Time.unscaledTimeAsDouble;
            UpdateProgress(0f);
        }

        public void OpenInstaller()
        {
            if (_currentWindow == downloadComplete)
                ShowWindow(installer);
        }

        public void ReturnToConfirmation()
        {
            if (_currentWindow != null && _currentWindow != downloadConfirm)
                ShowWindow(downloadConfirm);
        }

        public void FinishInstallation()
        {
            if (_currentWindow != installer)
                return;

            SoundManager.Play(SoundType.InstallComplete);
            IsInstalled = true;
            StopSequence();
            onInstalled.Invoke();
        }

        public void StopSequence()
        {
            var closing = _currentWindow;
            _currentWindow = null;
            if (closing != null)
                closing.CloseWindow();
        }

        public void ResetSequence()
        {
            IsInstalled = false;
            StopSequence();
        }

        private bool ShowWindow(ViewerSequenceWindow window)
        {
            if (AbstractWindow.IsBlockedBy(window))
                return false;

            StopSequence();
            transform.SetAsLastSibling();
            _currentWindow = window;
            window.OpenWindow();
            return true;
        }

        private void Update()
        {
            if (_currentWindow != downloadProgress)
                return;

            float elapsed = (float)(Time.unscaledTimeAsDouble - _downloadStartedAt);
            UpdateProgress(elapsed);
            if (elapsed >= DownloadSeconds && ShowWindow(downloadComplete))
                SoundManager.Play(SoundType.DownloadComplete);
        }

        private void UpdateProgress(float elapsed)
        {
            float normalized = Mathf.Clamp01(elapsed / DownloadSeconds);
            progressBar.SetValueWithoutNotify(Mathf.Lerp(progressBar.minValue, progressBar.maxValue, normalized));
            progressPercent.SetText("{0}%", Mathf.FloorToInt(normalized * 100f));
            remainingTime.SetText("남은 시간 : {0}초 ({1:0.00} GB / 1.94 GB)",
                Mathf.CeilToInt(Mathf.Max(0f, DownloadSeconds - elapsed)), FileSizeGb * normalized);
        }
    }
}
