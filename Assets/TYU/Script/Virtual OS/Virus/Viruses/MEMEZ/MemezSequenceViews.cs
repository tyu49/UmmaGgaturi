using UnityEngine;
using UnityEngine.EventSystems;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezSequenceViews : MonoBehaviour
    {
        [field: SerializeField] public StillUsingComputer Warning { get; private set; }
        [field: SerializeField] public MemezNotepad Notepad { get; private set; }
        [field: SerializeField] public MemezScreenEffects Effects { get; private set; }
        [field: SerializeField] public MemezDetection Detection { get; private set; }

        private EventSystem _input;
        private GameObject _previousSelection;

        private void Awake()
        {
            _input = EventSystem.current;
            if (_input == null)
                return;

            _previousSelection = _input.currentSelectedGameObject;
            _input.SetSelectedGameObject(null);
        }

        private void OnDestroy()
        {
            if (_input != null && _previousSelection != null && _previousSelection.activeInHierarchy &&
                _input.currentSelectedGameObject == null)
                _input.SetSelectedGameObject(_previousSelection);
        }
    }
}
