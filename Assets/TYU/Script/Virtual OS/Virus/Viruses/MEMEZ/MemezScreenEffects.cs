using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezScreenEffects : MonoBehaviour
    {
        [SerializeField] private GameObject flash;
        [SerializeField] private RectTransform errors;
        [SerializeField] private ErrorWindow errorPrefab;

        private static readonly Vector2[] ErrorPositions =
        {
            new(0.24f, 0.68f), new(0.71f, 0.66f), new(0.48f, 0.48f),
            new(0.28f, 0.33f), new(0.73f, 0.31f)
        };

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                flash.SetActive(true);
                yield return new WaitForSecondsRealtime(0.14f);
                flash.SetActive(false);
                yield return new WaitForSecondsRealtime(0.42f);
            }

            foreach (var position in ErrorPositions)
            {
                ShowErrorAt(position);
                yield return new WaitForSecondsRealtime(0.19f);
            }

            yield return new WaitForSecondsRealtime(1f);
            gameObject.SetActive(false);
        }

        private void ShowErrorAt(Vector2 position)
        {
            var error = Instantiate(errorPrefab, errors, false);
            var rect = (RectTransform)error.transform;
            rect.anchorMin = position;
            rect.anchorMax = position;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(390f, 190f);
            rect.localScale = Vector3.one * 0.8f;

            if (error.TryGetComponent<Image>(out var backdrop))
                backdrop.enabled = false;
            var group = error.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            error.ShowErrorWindow();
        }
    }
}
