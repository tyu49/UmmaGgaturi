using UnityEngine;

namespace LatteLover.RetroMailUI
{
    // Optional local preview only. No web, filesystem, process launching or real installation.
    public sealed class RetroMailDemo : MonoBehaviour
    {
        public RetroMailWindowView[] windows;
        public GameObject desktopStartButton;
        public float simulatedDownloadSeconds = 7f;
        private float progress;
        private bool downloading;
        private void Awake()
        {
            foreach (var view in windows)
            {
                var current = view;
                current.onClose.AddListener(() => Close(current));
                current.onCancel.AddListener(() => Cancel(current));
                current.onMinimize.AddListener(() => { current.Hide(); desktopStartButton.SetActive(true); });
                current.onInbox.AddListener(OpenInbox);
                current.onOpenMail.AddListener(() => ShowOnly(RetroMailScreen.ReadMail));
                current.onToggleFavorite.AddListener(() => {
                    if (current.favoriteStarButton)
                        current.favoriteStarButton.image.color = current.favoriteStarButton.image.color == Color.yellow ? Color.white : Color.yellow;
                });
                current.onPrimary.AddListener(() => Next(current.screen));
            }
            OpenInbox();
        }
        public void OpenInbox() { downloading = false; ShowOnly(RetroMailScreen.Inbox); }
        private void ShowOnly(RetroMailScreen screen)
        {
            desktopStartButton.SetActive(false);
            foreach (var view in windows) view.gameObject.SetActive(view.screen == screen);
        }
        private void Close(RetroMailWindowView view)
        {
            downloading = false; view.Hide(); desktopStartButton.SetActive(true);
        }
        private void Cancel(RetroMailWindowView view)
        {
            downloading = false;
            ShowOnly(view.screen == RetroMailScreen.Installer ? RetroMailScreen.DownloadComplete : RetroMailScreen.ReadMail);
        }
        private void Next(RetroMailScreen screen)
        {
            switch (screen)
            {
                case RetroMailScreen.ReadMail: ShowOnly(RetroMailScreen.DownloadConfirm); break;
                case RetroMailScreen.DownloadConfirm:
                    progress = 0; downloading = true; ShowOnly(RetroMailScreen.DownloadProgress); break;
                case RetroMailScreen.DownloadComplete: ShowOnly(RetroMailScreen.Installer); break;
                case RetroMailScreen.Installer:
                    // The art package intentionally has no real installation implementation.
                    downloading = false; ShowOnly(RetroMailScreen.DownloadComplete); break;
            }
        }
        private void Update()
        {
            if (!downloading) return;
            progress = Mathf.Clamp01(progress + Time.unscaledDeltaTime / Mathf.Max(1, simulatedDownloadSeconds));
            foreach (var view in windows)
                if (view.screen == RetroMailScreen.DownloadProgress)
                    view.SetProgress(progress, $"남은 시간 : {Mathf.CeilToInt((1 - progress) * simulatedDownloadSeconds)}초 ({progress * 1.94f:0.00} GB / 1.94 GB)");
            if (progress >= 1) { downloading = false; ShowOnly(RetroMailScreen.DownloadComplete); }
        }
    }
}
