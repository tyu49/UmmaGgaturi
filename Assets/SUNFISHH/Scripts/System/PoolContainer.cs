using UnityEngine;

namespace SUNFISHH.Scripts.System
{
    // 루트 캔버스 밑 Poolobj/{이름} 정리용 부모
    public static class PoolContainer
    {
        private const string ROOT_NAME = "Poolobj";

        public static Transform Get(Transform from, string poolName)
        {
            var canvas = from.GetComponentInParent<Canvas>();
            Transform canvasRoot = canvas != null ? canvas.rootCanvas.transform : null;
            Transform root = FindOrCreate(canvasRoot, ROOT_NAME);
            return FindOrCreate(root, poolName);
        }

        private static Transform FindOrCreate(Transform parent, string objName)
        {
            if (parent != null)
            {
                var found = parent.Find(objName);
                if (found != null) return found;
            }

            var obj = new GameObject(objName, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            if (parent != null) obj.layer = parent.gameObject.layer;
            return obj.transform;
        }
    }
}
