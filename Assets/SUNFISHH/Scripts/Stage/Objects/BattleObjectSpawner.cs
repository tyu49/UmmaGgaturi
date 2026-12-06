using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage.Objects
{
    // 폴더(주기 추가, 최대 수)와 휴지통(1개, 창 좌/우) 생성
    public class BattleObjectSpawner : MonoBehaviour
    {
        [SerializeField] private StageSettingsSO settings;
        [SerializeField] private FolderObstacle folderPrefab;
        [SerializeField] private TrashCanCover trashPrefab;
        [SerializeField] private LayerMask whatIsEnemy = 1 << 12;
        [SerializeField] private int placeTries = 20;

        private readonly List<BoxCollider2D> _ranges = new();
        private readonly List<FolderObstacle> _folders = new();
        private readonly List<TrashCanCover> _trashes = new();
        private readonly Dictionary<Transform, PoolManager<FolderObstacle>> _folderPools = new();
        private PlayerAgent _player;
        private bool _running;
        private float _nextFolderTime;

        public void Begin(IReadOnlyList<BoxCollider2D> ranges, BoxCollider2D trashRange)
        {
            if (settings == null) return;

            _ranges.Clear();
            foreach (var r in ranges)
                if (r != null) _ranges.Add(r);
            _player = FindAnyObjectByType<PlayerAgent>();

            for (int i = 0; i < settings.TrashCount; ++i) SpawnTrash(trashRange != null ? trashRange : RandomRange(), i);
            for (int i = 0; i < settings.FolderStartCount; ++i) SpawnFolder();

            _nextFolderTime = Time.time + settings.FolderInterval;
            _running = true;
        }

        public void Stop() => _running = false;

        private void Update()
        {
            if (!_running || Time.time < _nextFolderTime) return;
            _nextFolderTime = Time.time + settings.FolderInterval;

            _folders.RemoveAll(f => f == null || f.IsDead || !f.gameObject.activeInHierarchy);
            if (_folders.Count < settings.FolderMaxCount) SpawnFolder();
        }

        private void SpawnFolder()
        {
            if (folderPrefab == null) return;
            var range = RandomRange();
            if (range == null || !TryFindFreePoint(range, settings.FolderSize, out Vector2 pos)) return;

            Transform window = WindowOf(range);
            if (!_folderPools.TryGetValue(window, out var pool))
            {
                pool = new PoolManager<FolderObstacle>(folderPrefab, 0, window);
                _folderPools.Add(window, pool);
            }

            var folder = pool.GetPoolItem();
            folder.transform.SetAsLastSibling();
            folder.SetDespawnHandler(e => pool.Return((FolderObstacle)e));
            folder.Place(range, pos, settings.FolderSize);
            _folders.Add(folder);
        }

        private void SpawnTrash(BoxCollider2D range, int index)
        {
            if (trashPrefab == null || range == null) return;

            Rect r = AbstractAgent.GetWorldRect(range);
            float half = settings.TrashSize.x * 0.5f + settings.TrashEdgeMargin;
            bool left = (Random.value < 0.5f) ^ (index % 2 == 1);
            var pos = new Vector2(left ? r.xMin + half : r.xMax - half, r.center.y);

            var trash = Instantiate(trashPrefab, WindowOf(range));
            trash.Place(range, pos, settings.TrashSize);
            _trashes.Add(trash);
        }

        private bool TryFindFreePoint(BoxCollider2D range, Vector2 size, out Vector2 pos)
        {
            Rect r = AbstractAgent.GetWorldRect(range);
            Vector2 pad = size * 0.5f + Vector2.one * 10f;
            float clearance = settings.SpawnClearance + Mathf.Max(size.x, size.y) * 0.5f;

            for (int i = 0; i < placeTries; ++i)
            {
                pos = new Vector2(Random.Range(r.xMin + pad.x, r.xMax - pad.x), Random.Range(r.yMin + pad.y, r.yMax - pad.y));
                if (IsFree(pos, clearance, size)) return true;
            }
            pos = default;
            return false;
        }

        // 플레이어·몬스터·다른 오브젝트와 겹치지 않게
        private bool IsFree(Vector2 pos, float clearance, Vector2 size)
        {
            if (_player != null && ((Vector2)_player.transform.position - pos).sqrMagnitude < clearance * clearance) return false;
            if (Physics2D.OverlapCircle(pos, clearance, whatIsEnemy) != null) return false;

            float radius = Mathf.Max(size.x, size.y);
            foreach (var trash in _trashes)
                if (trash != null && trash.Blocking.Overlaps(pos, radius)) return false;
            foreach (var folder in _folders)
                if (folder != null && folder.gameObject.activeInHierarchy && folder.Blocking.Overlaps(pos, radius)) return false;
            return true;
        }

        private BoxCollider2D RandomRange()
        {
            int count = 0;
            BoxCollider2D picked = null;
            foreach (var range in _ranges)
            {
                if (range == null || !range.gameObject.activeInHierarchy) continue;
                if (Random.Range(0, ++count) == 0) picked = range;
            }
            return picked;
        }

        private static Transform WindowOf(BoxCollider2D range) =>
            range.transform.parent != null ? range.transform.parent : range.transform;
    }
}
