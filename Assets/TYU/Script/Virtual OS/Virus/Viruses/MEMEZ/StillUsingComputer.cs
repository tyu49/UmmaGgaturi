using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class StillUsingComputer : MonoBehaviour
    {
        public enum Answer { Pending, No, Closed }

        [SerializeField] private Button noButton;
        [SerializeField] private Button closeButton;

        public Answer Choice { get; private set; }

        private void Awake()
        {
            noButton.onClick.AddListener(SelectNo);
            closeButton.onClick.AddListener(SelectClose);
        }

        public void Show()
        {
            Choice = Answer.Pending;
            gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(noButton.gameObject);
        }

        public void Hide()
        {
            var input = EventSystem.current;
            if (input != null && input.currentSelectedGameObject != null &&
                input.currentSelectedGameObject.transform.IsChildOf(transform))
                input.SetSelectedGameObject(null);
            gameObject.SetActive(false);
        }

        private void SelectNo() => Resolve(Answer.No);
        private void SelectClose() => Resolve(Answer.Closed);

        private void Resolve(Answer answer)
        {
            if (Choice == Answer.Pending)
                Choice = answer;
        }
    }
}
