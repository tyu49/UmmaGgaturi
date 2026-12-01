using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezNotepad : MonoBehaviour
    {
        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);
    }
}
