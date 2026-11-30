using System.Collections;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public sealed class MemezDetection : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float seconds = 3f;

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(seconds);
            gameObject.SetActive(false);
        }
    }
}
