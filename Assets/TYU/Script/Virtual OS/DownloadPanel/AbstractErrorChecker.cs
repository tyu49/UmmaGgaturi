using System;
using System.Collections.Generic;
using SUNFISHH.Scripts;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.Virus;
using UnityEditor;
using UnityEngine;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public abstract class AbstractErrorChecker : AbstractWindow
    {
        [SerializeField] protected List<VirusCheckerBox> checkers;
        [SerializeField] protected ApplicationSO downloadApp;
        [SerializeField] protected VirusEnum VirusType;
        protected int _errorChecks;
        protected List<VirusEnum> _viruses;
        public event Action OnEssentialDidntCheck;
        public void GetDataFromCheckers()
        {
            _errorChecks = 0;
            _viruses = new List<VirusEnum>();
            foreach (var checker in checkers)
            {
                var virus = checker.GetVirusState();
                if (virus != VirusEnum.None)
                    _viruses.Add(virus);
                if (checker.EssentialCheck()) continue;
                OnEssentialDidntCheck?.Invoke();
            }
        }

        public List<VirusCheckerBox> GetEnabledCheckers()
        {
            var data = new List<VirusCheckerBox>();
            foreach (var checker in checkers)
            {
                if(checker.CurrentState)
                    data.Add(checker);
            }
            return data;
        }
        public virtual void StartDownload()
        {
            EventBus<MakeNewApp>.Publish(new MakeNewApp(downloadApp));
        }
    }
}