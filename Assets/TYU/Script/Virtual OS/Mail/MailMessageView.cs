using System;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Mail
{
    public sealed class MailMessageView : MonoBehaviour
    {
        [SerializeField] private GameObject unreadBadge;
        [SerializeField] private Text[] starLabels;

        public bool IsStarred { get; private set; }
        public event Action StarChanged;

        public void MarkRead() => unreadBadge.SetActive(false);

        public void ToggleStar()
        {
            IsStarred = !IsStarred;
            foreach (var label in starLabels)
                label.text = IsStarred ? "★" : "☆";
            StarChanged?.Invoke();
        }
    }
}
