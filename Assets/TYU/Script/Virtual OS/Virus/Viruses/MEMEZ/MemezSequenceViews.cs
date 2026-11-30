using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezSequenceViews : MonoBehaviour
    {
        [field: SerializeField] public StillUsingComputer Warning { get; private set; }
        [field: SerializeField] public MemezNotepad Notepad { get; private set; }
        [field: SerializeField] public MemezScreenEffects Effects { get; private set; }
        [field: SerializeField] public MemezDetection Detection { get; private set; }

        private Font _font;
        private EventSystem _input;
        private GameObject _previousSelection;

        private void Awake()
        {
            _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo", "Arial" }, 24);
            if (_font != null)
                foreach (var label in GetComponentsInChildren<Text>(true))
                    label.font = _font;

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
            if (_font != null)
                Destroy(_font);
        }
    }
}
