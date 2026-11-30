using UnityEngine;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    [RequireComponent(typeof(TrailRenderer))]
    public class PixelTrail : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1f)] private float pixelsPerUnit = 16f;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 position = target.position;

            position.x = Mathf.Round(position.x * pixelsPerUnit) / pixelsPerUnit;
            position.y = Mathf.Round(position.y * pixelsPerUnit) / pixelsPerUnit;

            transform.position = position;
        }
    }
}