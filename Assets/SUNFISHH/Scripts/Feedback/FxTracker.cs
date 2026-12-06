using Latte_Lover.LHS_PackageImport._03._Scripts;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class FxTracker : MonoBehaviour
    {
        private EffectPlayer _fx;
        private Transform _follow;
        private Vector2 _offset;
        private float _endTime;
        private Object _owner;
        private bool _active;

        public static void Bind(EffectPlayer fx, Transform follow, Vector2 offset, float life, Object owner)
        {
            if (!fx.TryGetComponent(out FxTracker tracker)) tracker = fx.gameObject.AddComponent<FxTracker>();
            tracker._fx = fx;
            tracker._follow = follow;
            tracker._offset = offset;
            tracker._endTime = life > 0f ? Time.time + life : float.PositiveInfinity;
            tracker._owner = owner;
            tracker._active = true;
            tracker.Snap();
        }
        
        public static void Release(EffectPlayer fx, Object owner)
        {
            if (fx == null || !fx.gameObject.activeSelf) return;
            if (!fx.TryGetComponent(out FxTracker tracker) || !tracker._active || tracker._owner != owner) return;
            fx.Release();
        }

        public static bool IsOwnedBy(EffectPlayer fx, Object owner)
        {
            return fx != null && fx.gameObject.activeSelf && fx.TryGetComponent(out FxTracker t) && t._active && t._owner == owner;
        }

        private void LateUpdate()
        {
            if (!_active) return;

            if (Time.time >= _endTime)
            {
                _active = false;
                _fx.Release();
                return;
            }

            if (_follow == null) return;
            if (!_follow.gameObject.activeInHierarchy)
            {
                _active = false;
                _fx.Release();
                return;
            }
            Snap();
        }

        private void Snap()
        {
            if (_follow != null)
                transform.position = UIEffectCamera.ToFx((Vector2)_follow.position + _offset);
        }

        private void OnDisable()
        {
            _active = false;
            _follow = null;
            _owner = null;
        }
    }
}
