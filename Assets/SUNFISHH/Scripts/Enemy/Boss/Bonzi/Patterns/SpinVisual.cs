using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    public class SpinVisual : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 720f;

        private void Update()
        {
            transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
        }
    }
}
