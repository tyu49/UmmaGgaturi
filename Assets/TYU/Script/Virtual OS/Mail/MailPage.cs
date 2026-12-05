using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TYU.Script.Virtual_OS.Mail
{
    public class MailPage : MonoBehaviour
    {
        [SerializeField] private CanvasGroup myPage;

        public event Action<MailPage> OnPageClicked;

        internal bool HasContent => myPage != null;

        public void TryShow()
        {
            Debug.Log(3);
            OnPageClicked?.Invoke(this);
        }

        public void ChangePage(bool visible)
        {
            if (myPage == null)
                return;

            myPage.alpha = visible ? 1f : 0f;
            myPage.interactable = visible;
            myPage.blocksRaycasts = visible;
        }
    }
}
