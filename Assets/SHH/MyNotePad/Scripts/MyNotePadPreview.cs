using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace UnityMyNotePad
{
    public sealed class MyNotePadPreview : MonoBehaviour
    {
        [SerializeField] private MyNotePadWindow window;

        private void Start()
        {
            if (EventSystem.current == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            window.Show();
        }
    }
}
