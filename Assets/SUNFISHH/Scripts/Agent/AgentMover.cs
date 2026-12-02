using UnityEngine;

namespace SUNFISHH.Scripts.Player
{
    public class AgentMover : MonoBehaviour
    {
        public bool IsKnockback { get; private set; }

        private Vector2 _kbFrom;
        private Vector2 _kbTo;
        private float _kbDuration;
        private float _kbElapsed;

        public void Move()
        {
            if (!IsKnockback) return;

            _kbElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_kbElapsed / _kbDuration);
            SetPosition(Vector2.Lerp(_kbFrom, _kbTo, 1f - (1f - t) * (1f - t)));
            if (t >= 1f) IsKnockback = false;
        }

        public void Follow(Vector2 target, float lerp)
        {
            SetPosition(Vector2.Lerp(transform.position, target, lerp));
        }

        public void Knockback(Vector2 to, float duration)
        {
            if (duration <= 0f)
            {
                SetPosition(to);
                IsKnockback = false;
                return;
            }

            _kbFrom = transform.position;
            _kbTo = to;
            _kbDuration = duration;
            _kbElapsed = 0f;
            IsKnockback = true;
        }

        public void StopKnockback() => IsKnockback = false;

        public void SetPosition(Vector2 pos)
        {
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }
    }
}
