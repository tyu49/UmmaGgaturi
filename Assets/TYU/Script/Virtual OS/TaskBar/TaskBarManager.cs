using System.Collections.Generic;
using SUNFISHH.Scripts;
using TYU.Script.Virtual_OS.Application;
using UnityEngine;

namespace TYU.Script.Virtual_OS.TaskBar
{
    public class TaskBarManager : MonoBehaviour
    {
        [SerializeField] private Canvas taskBarCanvas;
        [SerializeField] private GameObject appBase;
        [field: SerializeField] public TaskBarAppMover AppMover;
        private List<TaskBarApplication> _tBApps = new();
        private Dictionary<ApplicationSO, TaskBarApplication> _appDict = new();
        private readonly List<TaskBarApplication> _hiddenPinnedApps = new();
        private AbstractWindow _battleWindow;
        private float _baseWidth;
        public void Initialize()
        {
            _baseWidth = (appBase.transform as RectTransform)!.sizeDelta.x;
            AppMover.Initialize(taskBarCanvas, this);
        }
        
        public TaskBarApplication MakeNewApp(ApplicationSO data, AbstractWindow window)
        {
            var go = Instantiate(appBase, transform);
            var tb = go.GetComponent<TaskBarApplication>();
            tb.Initialize(data, this, new Vector2(_tBApps.Count * _baseWidth, 0f), window);
            _appDict.TryAdd(data, tb);
            _tBApps.Add(tb);
            if (_battleWindow != null && window != _battleWindow && data.LockInTaskBar)
                HidePinnedApp(tb);

            return tb;
        }

        private void SortApps()
        {
            int visibleIndex = 0;
            foreach (var app in _tBApps)
            {
                if (app != null && app.gameObject.activeSelf)
                    app.MoveTo(visibleIndex++ * _baseWidth);
            }
        }

        internal void ShowOnlyBattleApp(AbstractWindow battleWindow)
        {
            _battleWindow = battleWindow;
            AppMover.StopMove();
            foreach (var app in _tBApps.ToArray())
            {
                if (app.Window == battleWindow)
                    continue;

                if (app._myData.LockInTaskBar)
                    HidePinnedApp(app);
                else
                    RemoveApp(app._myData);
            }

            SortApps();
        }

        private void HidePinnedApp(TaskBarApplication app)
        {
            if (!app.gameObject.activeSelf)
                return;

            app.gameObject.SetActive(false);
            _hiddenPinnedApps.Add(app);
        }

        internal void RestorePinnedApps()
        {
            _battleWindow = null;
            foreach (var app in _hiddenPinnedApps)
            {
                if (app != null)
                    app.gameObject.SetActive(true);
            }

            _hiddenPinnedApps.Clear();
            SortApps();
        }

        public void RemoveApp(ApplicationSO data)
        {
            if (!_appDict.TryGetValue(data, out var key)) return;
            _tBApps.Remove(key);
            _hiddenPinnedApps.Remove(key);
            Destroy(_appDict[data].gameObject);
            _appDict.Remove(data);
            SortApps();
        }
        
        /*
         * 他人に優しいあんたにこの心がわかるものか
         * 人を呪うのが心地良い、たから詩を書いていた
         * 朝の報道ニュースにいつか乗り換え載ることが夢だった
         * その為に方包丁を研いでる
         *
         *  硝子を叩きつける音、
         * 何かのか紙を破くこと、
         * さよならの後の夕陽が美しいって、君だってわかるだろ
         */
        

        public void ChangePos(TaskBarApplication user, TaskBarApplication target)
        {
            if (!_tBApps.Contains(user) || !_tBApps.Contains(target))
            {
                Debug.LogError("이거 개병신 됌 ㅈ땜 그냥 코드 다시 써라");
                return;
            }

            int targetIdx = _tBApps.IndexOf(target);
            _tBApps.Remove(user);
            _tBApps.Insert(targetIdx, user);
            SortApps();
        }

        public bool CheckApp(ApplicationSO data) => _appDict.ContainsKey(data);
        
        


    }
}
