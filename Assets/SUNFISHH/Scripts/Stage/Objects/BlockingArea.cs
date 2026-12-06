using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage.Objects
{
    // 이동이 위치 직접 지정 방식이라 물리 충돌 대신 매 프레임 밀어냄 (플레이어·몬스터 통과 불가)
    public class BlockingArea : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new(40f, 40f);
        [SerializeField] private LayerMask whatIsEnemy = 1 << 12;
        [SerializeField] private float agentPadding = 12f;

        private static PlayerAgent _player;
        private AgentMover _playerMover;
        private readonly Collider2D[] _hits = new Collider2D[16];
        private ContactFilter2D _filter;

        public BoxCollider2D OwnerRange { get; set; } // 같은 창의 대상만 밀어냄

        public Vector2 Size
        {
            get => size;
            set => size = value;
        }

        public Rect WorldRect
        {
            get
            {
                Vector2 half = size * 0.5f * transform.lossyScale.x;
                return new Rect((Vector2)transform.position - half, half * 2f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => _player = null;

        private void Awake()
        {
            _filter = new ContactFilter2D { useLayerMask = true, layerMask = whatIsEnemy, useTriggers = true };
        }

        private void LateUpdate()
        {
            Rect rect = WorldRect;

            if (_player == null) _player = FindAnyObjectByType<PlayerAgent>();
            if (_player != null && !_player.IsDead && SameRange(_player.CurRange) && PushOut(_player.transform, rect, agentPadding, out Vector2 to))
            {
                if (_playerMover == null) _player.TryGetComponent(out _playerMover);
                if (_playerMover != null)
                {
                    _playerMover.StopKnockback(); // 대시·넉백으로도 못 뚫게
                    _playerMover.SetPosition(to);
                }
            }

            int count = Physics2D.OverlapBox(rect.center, rect.size + Vector2.one * (agentPadding * 2f), 0f, _filter, _hits);
            for (int i = 0; i < count; ++i)
            {
                var col = _hits[i];
                if (col == null || col.transform == transform || col.GetComponent<BlockingArea>() != null) continue;
                if (!col.TryGetComponent(out AbstractEnemy enemy) || enemy.IsDead || !SameRange(enemy.Range)) continue;
                if (PushOut(enemy.transform, rect, agentPadding, out Vector2 pos)) enemy.SetPosition(pos);
            }
        }

        private bool SameRange(BoxCollider2D range) => OwnerRange == null || range == OwnerRange;

        public bool Overlaps(Vector2 point, float radius)
        {
            Rect r = WorldRect;
            return point.x > r.xMin - radius && point.x < r.xMax + radius && point.y > r.yMin - radius && point.y < r.yMax + radius;
        }

        // 가장 가까운 변 바깥으로
        private static bool PushOut(Transform agent, Rect rect, float padding, out Vector2 result)
        {
            Vector2 p = agent.position;
            result = p;
            float left = p.x - (rect.xMin - padding);
            float right = rect.xMax + padding - p.x;
            float down = p.y - (rect.yMin - padding);
            float up = rect.yMax + padding - p.y;
            if (left <= 0f || right <= 0f || down <= 0f || up <= 0f) return false;

            float min = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
            if (min == left) result.x -= left;
            else if (min == right) result.x += right;
            else if (min == down) result.y -= down;
            else result.y += up;
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Rect r = WorldRect;
            Gizmos.DrawWireCube(r.center, r.size);
        }
    }
}
