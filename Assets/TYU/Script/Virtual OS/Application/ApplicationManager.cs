using System;
using System.Collections.Generic;
using NUnit.Framework.Internal;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Install;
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
        private void Awake()
        {
            if (!MakeSingleton()) return;
            _points = _pointMaker.MakePositions(pointCanvas);
            appMover.Initialize(applicationCanvas);
            tBManager.Initialize();
            foreach (var app in defaultApps)
                TryMakeApplication(new MakeNewApp(app));
            EventBus<MakeNewApp>.Subscribe(TryMakeApplication);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            EventBus<MakeNewApp>.Unsubscribe(TryMakeApplication);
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

        internal bool CanOpenWindow(AbstractWindow window) => _battleWindow == null || _battleWindow == window;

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

                if (window is InstallerWindow installer)
                    installer.CancelInstall();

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
