using System;
using System.Collections.Generic;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.System;
using TYU.Script.Virtual_OS.Mail;
using TYU.Script.Virtual_OS.TaskBar;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Application
{
    public class ApplicationManager : MonoSingleton<ApplicationManager>
    {
        [SerializeField] private List<ApplicationSO> defaultApps;
        [SerializeField] private Canvas pointCanvas;
        [SerializeField] private Canvas applicationCanvas;
        [field : SerializeField] public Canvas WindowCanvas { get;private set; }
        [field : SerializeField] public ApplicationMover appMover { get; private set; }
        [SerializeField] private TaskBarManager tBManager;
        [SerializeField]private PointMaker _pointMaker;
        private List<AppPoint> _points;
        private AbstractWindow _battleWindow;
        private readonly List<Application> _installedApps = new();
        private readonly Dictionary<int, HashSet<Application>> _stageCheckpoints = new();

        private void Awake()
        {
            if (!MakeSingleton()) return;
            _points = _pointMaker.MakePositions(pointCanvas);
            appMover.Initialize(applicationCanvas);
            tBManager.Initialize();
            foreach (var app in defaultApps)
                TryMakeApplication(new MakeNewApp(app));
            // 체크포인트 0: 게임 시작 직후(기본 앱만 설치된 상태)
            CaptureCheckpoint(0);
            EventBus<MakeNewApp>.Subscribe(TryMakeApplication);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            EventBus<MakeNewApp>.Unsubscribe(TryMakeApplication);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            // 스테이지 클리어 직후의 설치 앱 목록을 해당 스테이지 체크포인트로 자동 저장합니다.
            if (result.IsClear)
                CaptureCheckpoint(result.Stage);
        }

        public void CaptureCheckpoint(int checkpointStage)
        {
            _installedApps.RemoveAll(app => app == null);
            _stageCheckpoints[checkpointStage] = new HashSet<Application>(_installedApps);
        }

        /// <summary>
        /// 지정 체크포인트(0=게임 시작, 1=1스테이지 클리어 직후 등) 이후에 설치된 앱들을 모두 제거합니다.
        /// </summary>
        public void RestoreAppsToCheckpoint(int checkpointStage)
        {
            if (!_stageCheckpoints.TryGetValue(checkpointStage, out var keepSet)
                && !_stageCheckpoints.TryGetValue(0, out keepSet))
                return;

            for (int i = _installedApps.Count - 1; i >= 0; i--)
            {
                var app = _installedApps[i];
                if (app == null)
                {
                    _installedApps.RemoveAt(i);
                    continue;
                }

                if (keepSet.Contains(app))
                    continue;

                _installedApps.RemoveAt(i);
                app.Uninstall();
            }
        }

        public void TryMakeApplication(MakeNewApp data)
        {
            for (int x = 0; x < 18; ++x)
            {
                bool isEnd = false;
                for (int y = 0; y < 10; ++y)
                {
                    var point = _points[x + y*18];
                    if (point.curApp == null)
                    {
                        var newApp = Instantiate(data.Data.BaseApp, applicationCanvas.transform);
                        newApp.Initialize(data.Data, point, this);
                        _installedApps.Add(newApp);
                        if (data.OpenAfterInstall)
                            newApp.Open();
                        isEnd = true;
                        break;
                    }
                }

                if (isEnd) break;
            }
        }

        public bool CheckTbApp(ApplicationSO data) => tBManager.CheckApp(data);
        public TaskBarApplication MakeTbApp(ApplicationSO data, AbstractWindow window) => tBManager.MakeNewApp(data, window);
        public void RemoveTbApp(ApplicationSO data) => tBManager.RemoveApp(data);

        internal bool CanOpenWindow(AbstractWindow window) =>
            WindowCanvas.gameObject.activeInHierarchy && (_battleWindow == null || _battleWindow == window);

        internal void EnterBattleWindowMode(AbstractWindow battleWindow)
        {
            if (_battleWindow != null)
                return;

            _battleWindow = battleWindow;
            foreach (var viewer in WindowCanvas.GetComponentsInChildren<ViewerSequence>())
            {
                if (!viewer.transform.IsChildOf(battleWindow.transform))
                    viewer.StopSequence();
            }

            var windows = WindowCanvas.GetComponentsInChildren<AbstractWindow>();
            foreach (var window in windows)
            {
                if (window == null || window == battleWindow || window.transform.IsChildOf(battleWindow.transform) || !window.IsOpen)
                    continue;

                window.CloseWindow();
            }

            tBManager.ShowOnlyBattleApp(battleWindow);
        }

        internal void ExitBattleWindowMode(AbstractWindow battleWindow)
        {
            if (_battleWindow != battleWindow)
                return;

            _battleWindow = null;
            if (tBManager != null)
                tBManager.RestorePinnedApps();
        }

    }

    public class MakeNewApp
    {
        public MakeNewApp(ApplicationSO data, bool openAfterInstall = false)
        {
            Data = data;
            OpenAfterInstall = openAfterInstall;
        }
        public ApplicationSO Data { get; private set; }
        public bool OpenAfterInstall { get; }
    }
}
