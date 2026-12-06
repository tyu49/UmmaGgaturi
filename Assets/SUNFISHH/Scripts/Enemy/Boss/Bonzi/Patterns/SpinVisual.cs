using UnityEngine;

namespace SUNFISHH.Scripts.Enemy.Bonzi
{
    // 자식 이미지만 회전 (루트 회전은 TrashCanCover가 씀)
    public class SpinVisual : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 720f;

        private void Update()
        {
            transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
        }
    }
}
