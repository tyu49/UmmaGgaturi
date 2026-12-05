using System.Collections;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezDetection : MonoBehaviour
    {
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private EventChannelSO firstBattle;

        private bool _dismissed;

        private void Awake()
        {
            confirmButton.onClick.AddListener(Dismiss);
            closeButton.onClick.AddListener(Dismiss);
        }

        public IEnumerator Play()
        {
            _dismissed = false;
            gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);

            yield return new WaitUntil(() => _dismissed);

            var input = EventSystem.current;
            var selection = input != null ? input.currentSelectedGameObject : null;
            if (selection != null && selection.transform.IsChildOf(transform))
                input.SetSelectedGameObject(null);
            firstBattle.RaiseEvent(new FirstStageBattle());
            gameObject.SetActive(false);
        }

        private void Dismiss() => _dismissed = true;
    }
}
