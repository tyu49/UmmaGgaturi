using System.Collections.Generic;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Mail
{
    public class MailPageController : MonoBehaviour
    {
        [SerializeField] private List<MailPage> _pages;

        private void Awake()
        {
            foreach (var page in _pages)
            {
                if (page != null)
                    page.OnPageClicked += TryChangePage;
            }
        }

        private void OnDestroy()
        {
            foreach (var page in _pages)
            {
                if (page != null)
                    page.OnPageClicked -= TryChangePage;
            }
        }
        public void TryChangePage(MailPage page)
        {
            if (!isActiveAndEnabled || page == null || !_pages.Contains(page))
                return;

            if (!page.HasContent)
            {
                Debug.LogWarning("Assign the content CanvasGroup on this mail page.", page);
                return;
            }

            foreach (var listedPage in _pages)
            {
                if (listedPage != null)
                    listedPage.ChangePage(false);
            }

            page.ChangePage(true);
        }
    }
}
