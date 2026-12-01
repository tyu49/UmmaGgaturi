using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Analytics;

namespace SUNFISHH.Scripts.Player
{
    public abstract class AbstractAgent : MonoBehaviour
    {
        [Header("Settings")]
        protected AgentMover moveCompo;
        protected AgentRenderer renderCompo;

        [SerializeField] protected Vector2 _rangeOffset;

        protected virtual void Awake()
        {
            moveCompo = GetComponent<AgentMover>();
            renderCompo = GetComponentInChildren<AgentRenderer>();
        }

        private void LateUpdate()
        {
        }

        protected virtual void Move()
        {
            moveCompo.Move();
        }

        // 콜라이더의 월드 사각형을 transform에서 바로 계산
        public static Rect GetWorldRect(BoxCollider2D col)
        {
            Transform t = col.transform;
            Vector2 half = col.size * 0.5f;
            Vector3 a = t.TransformPoint(col.offset - half);
            Vector3 b = t.TransformPoint(col.offset + half);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        public Vector2 ClampInRect(Rect r, Vector2 pos)
        {
            Vector2 pad = _rangeOffset;
            float left = r.xMin + pad.x;
            float right = r.xMax - pad.x;
            float bottom = r.yMin + pad.y;
            float top = r.yMax - pad.y;

            pos.x = left <= right ? Mathf.Clamp(pos.x, left, right) : r.center.x;
            pos.y = bottom <= top ? Mathf.Clamp(pos.y, bottom, top) : r.center.y;
            return pos;
        }

        /*public bool CheckRange(Vector2 nextMovePos)

        {
            foreach (var range in _moveRange)
            {
                if (range.bounds.Contains(nextMovePos)) return true;

                /*if (range.bounds.Contains(colliderCompo.bounds.min) &&
                    range.bounds.Contains(colliderCompo.bounds.max)) return;#1#
            }

            // 범위내가 아닐때 안으로 이동하는 로직
            return false;

        }*/
    }
}
