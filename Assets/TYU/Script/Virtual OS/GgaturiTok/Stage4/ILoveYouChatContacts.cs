using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ILoveYouChatContacts : MonoBehaviour
    {
        private const string RedHeart = "<color=#C92C48>❤</color>";

        [SerializeField] private Button priderEntry;
        [SerializeField] private Image scribble;
        [SerializeField] private Sprite[] penStrokes;
        [SerializeField] private TMP_Text girlfriendEntry;
        [SerializeField] private TMP_Text girlfriendHeader;

        private bool _priderMarked;
        private bool _wasEntryActive;
        private bool _wasInteractable;
        private bool _wasRaycastTarget;

        internal void BeginInfection()
        {
            if (_priderMarked)
                return;

            _priderMarked = true;
            _wasEntryActive = priderEntry.gameObject.activeSelf;
            _wasInteractable = priderEntry.interactable;
            _wasRaycastTarget = priderEntry.targetGraphic.raycastTarget;
            priderEntry.interactable = false;
            priderEntry.targetGraphic.raycastTarget = false;
            priderEntry.gameObject.SetActive(true);

            AddHeartTo(girlfriendEntry);
            AddHeartTo(girlfriendHeader);
            scribble.gameObject.SetActive(true);
            StartCoroutine(DrawOverPrider());
        }

        private IEnumerator DrawOverPrider()
        {
            var interval = new WaitForSecondsRealtime(0.065f);
            foreach (var stroke in penStrokes)
            {
                scribble.sprite = stroke;
                yield return interval;
            }
        }

        internal void RestorePrider()
        {
            if (!_priderMarked)
                return;

            StopAllCoroutines();
            scribble.gameObject.SetActive(false);
            priderEntry.targetGraphic.raycastTarget = _wasRaycastTarget;
            priderEntry.interactable = _wasInteractable;
            priderEntry.gameObject.SetActive(_wasEntryActive);
            _priderMarked = false;
        }

        internal static void AddHeartTo(TMP_Text label)
        {
            string name = label.text.TrimEnd();
            if (!name.EndsWith(RedHeart, StringComparison.Ordinal))
                label.text = label.text.Insert(name.Length, RedHeart);
        }
    }
}
