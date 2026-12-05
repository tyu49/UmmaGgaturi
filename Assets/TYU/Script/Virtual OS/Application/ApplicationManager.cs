using System;
using System.Collections.Generic;
using NUnit.Framework.Internal;
using SUNFISHH.Scripts;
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
        [SerializeField] private Application appBase;
        [field : SerializeField] public ApplicationMover appMover { get; private set; }
        [SerializeField] private ApplicationSO testSo;
        [SerializeField] private TaskBarManager tBManager;
        [SerializeField]private PointMaker _pointMaker;
        private List<AppPoint> _points;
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
                        
                        var newApp = Instantiate(appBase, applicationCanvas.transform);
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

        [ContextMenu("test")]
        public void tets() => TryMakeApplication(new MakeNewApp(testSo));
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
