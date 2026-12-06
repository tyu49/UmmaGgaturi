using System.Collections;
using System.Collections.Generic;
using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Player.Weapon;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.Stage.Objects;
using SUNFISHH.Scripts.System;
using SUNFISHH.Scripts.UI;
using TYU.Script.Virtual_OS.Virus;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    public class StageFlow : MonoBehaviour
    {
        [SerializeField] private StageSettingsSO settings;
        [SerializeField] private AbstractEnemy bossPrefab; 
        [SerializeField] private Transform bossSpawnPoint;
        [SerializeField] private List<EnemySpawner> spawners = new(); 
        [SerializeField] private BattleObjectSpawner objectSpawner;
        [SerializeField] private StageCombat stageCombat;
        [SerializeField] private UpgradeNotice notice;
        [SerializeField] private VirusEnum dangerSource = VirusEnum.MEMEZ;
        [SerializeField] private float shakeFrequency = 25f;
        [SerializeField] private StageIntro intro;

        [Header("Sound")]
        [SerializeField] private SoundType introSound = SoundType.Fear;
        [SerializeField] private SoundType bossAppearSound = SoundType.MemzAppear;
        [SerializeField] private SoundType noticeSound = SoundType.Warning;

        [Header("Test")]
        [SerializeField] private bool startOnPlay = true;
        [SerializeField] private bool useVirusManagerDanger;
        [SerializeField, Min(0)] private int trapCount;

        private AbstractEnemy _boss;
        private IStageBoss _stageBoss;
        private PlayerAgent _player;
        private VirusManager _virusManager;
        private bool _started;

        public StageContext Context { get; private set; }
        public AbstractEnemy Boss => _boss;
        public float StartDanger { get; private set; }
        public VirusEnum DangerSource => dangerSource;

        private void Awake()
        {
            spawners.RemoveAll(s => s == null);
            foreach (var spawner in spawners) spawner.enabled = false;
        }

        private void Start()
        {
            if (startOnPlay) StartBattle();
        }

        private void OnDestroy()
        {
            if (_boss != null) _boss.Died -= HandleBossDied;
            if (Context != null)
            {
                Context.NoticeRequested -= ShowNotice;
                Context.ShakeRequested -= Shake;
            }
        }

        [ContextMenu("Start Battle")]
        public void StartBattle()
        {
            if (_started) return;
            if (settings == null || bossPrefab == null || bossPrefab is not IStageBoss)
            {
                Debug.LogWarning($"[{name}] settings 또는 bossPrefab(IStageBoss)이 비어있음");
                return;
            }
            _started = true;

            _player = FindAnyObjectByType<PlayerAgent>();
            _virusManager = FindAnyObjectByType<VirusManager>();
            if (stageCombat == null) stageCombat = FindAnyObjectByType<StageCombat>();
            if (objectSpawner == null) objectSpawner = FindAnyObjectByType<BattleObjectSpawner>();
            if (notice == null) notice = FindAnyObjectByType<UpgradeNotice>(FindObjectsInactive.Include);

            int traps = DecideStartDanger();
            float danger01 = settings.MaxDanger <= 0f ? 0f : Mathf.Clamp01(StartDanger / settings.MaxDanger);
            Context = new StageContext(settings, _player, danger01, WindowRoot());
            Context.NoticeRequested += ShowNotice;
            Context.ShakeRequested += Shake;
            BuildWindows(traps);

            Debug.Log($"[StageFlow] {settings.name}: 함정 {traps}개, 시작 위험도 {StartDanger}");
            StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            SoundManager.Play(introSound);
            if (intro != null)
                yield return intro.Play(Context, notice);
            else if (settings.IntroTime > 0f) 
            {
                Context.Notice(settings.IntroTitle, string.Format(settings.IntroSubFormat, Mathf.CeilToInt(settings.IntroTime)));
                yield return new WaitForSeconds(settings.IntroTime);
            }

            if (!string.IsNullOrEmpty(settings.StartTitle))
            {
                Context.Notice(settings.StartTitle, settings.StartSub);
                Context.Shake(settings.StartShakeTime, settings.StartShakeStrength);
            }

            foreach (var spawner in spawners) spawner.enabled = true;
            SpawnBoss();
            if (objectSpawner != null) objectSpawner.Begin(Context.Ranges, BossRange());
        }

        private int DecideStartDanger()
        {
            if (useVirusManagerDanger && _virusManager != null)
            {
                StartDanger = _virusManager.GetDanger(dangerSource);
                return settings.TrapCountOf(StartDanger);
            }

            StartDanger = settings.StartDangerOf(trapCount);
            if (_virusManager != null)
            {
                float current = _virusManager.GetDanger(dangerSource);
                _virusManager.AddDanger(dangerSource, StartDanger - current, settings.MaxDanger);
            }
            return trapCount;
        }
        
        private void BuildWindows(int traps)
        {
            int mask = LayerMask.GetMask("Range");
            for (int i = 0; i < spawners.Count; ++i)
            {
                var spawner = spawners[i];
                var slot = settings.SlotOf(i);
                var weakness = slot != null ? slot.weakness : VaccineType.None;

                var entries = settings.MonstersOf(weakness);
                if (entries.Length == 0) Debug.LogWarning($"[StageFlow] {spawner.name}: {weakness} 약점 몬스터 없음");
                spawner.Configure(entries, settings.CountRateOf(traps));

                var range = spawner.WindowRange != null ? spawner.WindowRange : AbstractEnemy.FindWindowRange(spawner.transform, mask);
                string displayName = slot != null && !string.IsNullOrEmpty(slot.displayName) ? slot.displayName : spawner.transform.parent?.name;
                Context.Add(new StageWindow { Spawner = spawner, Range = range, DisplayName = displayName, Weakness = weakness });
            }
        }

        private RectTransform WindowRoot()
        {
            foreach (var spawner in spawners)
            {
                var range = spawner.WindowRange;
                if (range == null || range.transform.parent == null) continue;
                if (range.transform.parent.parent is RectTransform root) return root;
            }
            return null;
        }

        private BoxCollider2D BossRange()
        {
            if (bossSpawnPoint != null)
            {
                var range = AbstractEnemy.FindWindowRange(bossSpawnPoint, LayerMask.GetMask("Range"));
                if (range != null) return range;
            }
            return Context.Ranges.Count > 0 ? Context.Ranges[0] : null;
        }

        private void SpawnBoss()
        {
            var range = BossRange();
            if (range == null)
            {
                Debug.LogWarning($"[{name}] 보스를 둘 창 Range를 못 찾음");
                return;
            }

            Transform parent = range.transform.parent != null ? range.transform.parent : range.transform;
            _boss = Instantiate(bossPrefab, parent);
            _boss.SetPosition(bossSpawnPoint != null ? bossSpawnPoint.position : AbstractAgent.GetWorldRect(range).center);
            _boss.Died += HandleBossDied;
            SoundManager.Play(bossAppearSound);

            _stageBoss = (IStageBoss)_boss;
            _stageBoss.Begin(Context, range);
            if (stageCombat != null) stageCombat.SetBoss(_boss);
        }

        private void HandleBossDied(AbstractEnemy enemy)
        {
            enemy.Died -= HandleBossDied;
            _stageBoss?.End();

            foreach (var spawner in spawners)
                if (spawner != null) spawner.StopAndClear();

            foreach (var shot in Projectile.Actives.ToArray())
                if (shot != null && shot.FromEnemy) shot.Despawn();

            if (objectSpawner != null) objectSpawner.Stop();

            if (EffectManager.instance != null)
            {
                EffectManager.instance.ResetScreenInvert();
                EffectManager.instance.ResetPixel();
            }
        }

        private void ShowNotice(string title, string sub, Color color)
        {
            if (notice != null) notice.Show(title, sub, color);
            SoundManager.Play(noticeSound);
        }

        private void Shake(float duration, float strength)
        {
            if (EffectManager.instance == null || Context.WindowRoot == null) return;
            EffectManager.instance.PlayUIShake(Context.WindowRoot, duration, Vector2.one * strength, shakeFrequency, 0f, false);
        }
    }
}
