using System.Collections.Generic;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    public class StageWindow
    {
        public EnemySpawner Spawner;
        public BoxCollider2D Range;
        public string DisplayName;
        public VaccineType Weakness;
    }

    // StageFlow가 보스에게 넘기는 전투 정보
    public class StageContext
    {
        private readonly List<StageWindow> _windows = new();
        private readonly List<EnemySpawner> _spawners = new();
        private readonly List<BoxCollider2D> _ranges = new();

        public StageSettingsSO Settings { get; }
        public PlayerAgent Player { get; }
        public float Danger01 { get; }
        public RectTransform WindowRoot { get; }
        public IReadOnlyList<StageWindow> Windows => _windows;
        public IReadOnlyList<EnemySpawner> Spawners => _spawners;
        public IReadOnlyList<BoxCollider2D> Ranges => _ranges;

        public event global::System.Action<string, string, Color> NoticeRequested;
        public event global::System.Action<float, float> ShakeRequested;

        public StageContext(StageSettingsSO settings, PlayerAgent player, float danger01, RectTransform windowRoot)
        {
            Settings = settings;
            Player = player;
            Danger01 = danger01;
            WindowRoot = windowRoot;
        }

        public void Add(StageWindow window)
        {
            _windows.Add(window);
            if (window.Spawner != null) _spawners.Add(window.Spawner);
            if (window.Range != null && !_ranges.Contains(window.Range)) _ranges.Add(window.Range);
        }

        public StageWindow WindowOf(BoxCollider2D range)
        {
            foreach (var window in _windows)
                if (window.Range == range) return window;
            return null;
        }

        public void Notice(string title, string sub = "") => NoticeRequested?.Invoke(title, sub, Settings.NoticeColor);

        public void Shake(float duration, float strength) => ShakeRequested?.Invoke(duration, strength);
    }
}
