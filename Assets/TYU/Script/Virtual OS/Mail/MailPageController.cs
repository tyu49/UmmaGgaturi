using System.Collections.Generic;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Mail
{
    public class MailPageController : MonoBehaviour
    {
        private readonly List<MailPage> _pages = new();

        private void Awake()
        {
            foreach (Transform child in transform)
            {
                if (child.TryGetComponent<MailPage>(out var page))
                    _pages.Add(page);
            }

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

        public void AddPage(MailPage page) => _pages.Add(page);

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
