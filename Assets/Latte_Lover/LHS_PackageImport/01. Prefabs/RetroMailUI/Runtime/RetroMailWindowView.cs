using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LatteLover.RetroMailUI
{
    public enum RetroMailScreen { Inbox, ReadMail, DownloadConfirm, DownloadProgress, DownloadComplete, Installer }

    // Presentation bindings only. The host game owns downloads, installation and scene changes.
    [DisallowMultipleComponent]
    public sealed class RetroMailWindowView : MonoBehaviour
    {
        public RetroMailScreen screen;
        [Header("Window")]
        public RectTransform windowRect;
        public TMP_Text titleLabel;
        public Button closeButton;
        public Button minimizeButton;
        [Header("Mail")]
        public Button inboxButton, sentButton, favoritesButton, mailRowButton, favoriteStarButton;
        public TMP_Text senderLabel, subjectLabel, messageBodyLabel, unreadCountLabel;
        public ScrollRect messageScroll;
        [Header("Actions")]
        public Button primaryButton, cancelButton;
        [Header("File / progress")]
        public TMP_Text fileNameLabel, fileSizeLabel, savePathLabel, progressLabel, remainingLabel;
        public Slider progressBar;
        [Header("Installation options")]
        public Toggle requiredOption, rendererOption, pluginsOption, texturesOption;
        [Header("Connect game code here")]
        public UnityEvent onPrimary = new UnityEvent();
        public UnityEvent onCancel = new UnityEvent();
        public UnityEvent onClose = new UnityEvent();
        public UnityEvent onMinimize = new UnityEvent();
        public UnityEvent onOpenMail = new UnityEvent();
        public UnityEvent onInbox = new UnityEvent();
        public UnityEvent onSent = new UnityEvent();
        public UnityEvent onFavorites = new UnityEvent();
        public UnityEvent onToggleFavorite = new UnityEvent();

        public void InvokePrimary() => onPrimary.Invoke();
        public void InvokeCancel() => onCancel.Invoke();
        public void InvokeClose() => onClose.Invoke();
        public void InvokeMinimize() => onMinimize.Invoke();
        public void InvokeOpenMail() => onOpenMail.Invoke();
        public void InvokeInbox() => onInbox.Invoke();
        public void InvokeSent() => onSent.Invoke();
        public void InvokeFavorites() => onFavorites.Invoke();
        public void InvokeToggleFavorite() => onToggleFavorite.Invoke();
        public void Show() { gameObject.SetActive(true); transform.SetAsLastSibling(); }
        public void Hide() => gameObject.SetActive(false);

        public void SetFile(string fileName, string fileSize, string savePath)
        {
            if (fileNameLabel) fileNameLabel.text = fileName;
            if (fileSizeLabel) fileSizeLabel.text = fileSize;
            if (savePathLabel) savePathLabel.text = savePath;
        }

        // normalized: 0..1. remaining is already localized by the host application.
        public void SetProgress(float normalized, string remaining)
        {
            normalized = Mathf.Clamp01(normalized);
            if (progressBar) progressBar.SetValueWithoutNotify(normalized);
            if (progressLabel) progressLabel.text = Mathf.RoundToInt(normalized * 100f) + "%";
            if (remainingLabel) remainingLabel.text = remaining;
        }

        public void SetUnreadCount(int count)
        {
            if (!unreadCountLabel) return;
            unreadCountLabel.text = Mathf.Max(0, count).ToString();
            unreadCountLabel.transform.parent.gameObject.SetActive(count > 0);
        }
    }
}
