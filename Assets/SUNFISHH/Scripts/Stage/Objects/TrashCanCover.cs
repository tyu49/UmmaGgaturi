using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage.Objects
{
    [RequireComponent(typeof(BlockingArea))]
    public class TrashCanCover : MonoBehaviour
    {
        [SerializeField] private float suckTime = 0.25f;
        [SerializeField] private float spinAngle = 540f;

        private readonly List<Projectile> _hits = new();
        private readonly HashSet<Projectile> _sucking = new();

        public BlockingArea Blocking { get; private set; }

        private void Awake()
        {
            Blocking = GetComponent<BlockingArea>();
        }

        public void Place(BoxCollider2D range, Vector2 pos, Vector2 size)
        {
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            Blocking.OwnerRange = range;
            Blocking.Size = size;
            if (transform is RectTransform rt) AbstractWeapon.SetWorldSize(rt, size);
        }

        private void Update()
        {
            _hits.Clear();
            foreach (var shot in Projectile.Actives)
                if (shot != null && shot.enabled && Blocking.Overlaps(shot.transform.position, shot.Radius)) _hits.Add(shot);

            foreach (var shot in _hits) Suck(shot);
        }
        
        private void Suck(Projectile shot)
        {
            if (!_sucking.Add(shot)) return;

            shot.enabled = false;
            Transform t = shot.transform;
            Vector3 scale = t.localScale;
            Quaternion rotation = t.localRotation;

            Sequence.Create()
                .Group(Tween.Position(t, transform.position, suckTime, Ease.InQuad))
                .Group(Tween.Scale(t, Vector3.zero, suckTime, Ease.InQuad))
                .Group(Tween.LocalEulerAngles(t, t.localEulerAngles, t.localEulerAngles + new Vector3(0f, 0f, spinAngle), suckTime))
                .OnComplete(() =>
                {
                    _sucking.Remove(shot);
                    if (shot == null) return;
                    t.localScale = scale;
                    t.localRotation = rotation;
                    shot.enabled = true;
                    shot.Despawn();
                });
        }

        private void OnDisable()
        {
            _sucking.Clear();
        }
    }
}
