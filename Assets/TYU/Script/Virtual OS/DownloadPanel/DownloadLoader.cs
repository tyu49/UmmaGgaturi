using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.DownloadPanel
{
    public sealed class DownloadLoader : MonoBehaviour
    {

        [SerializeField] private TextMeshProUGUI fileNameText;
        [SerializeField] private TextMeshProUGUI downloadNameText;
        private List<DownloadLoaderData> _datas = new();
        private float _maxProgress;
        private float _progress;
        private WaitForSeconds _wait = new WaitForSeconds(0.5f);
        private bool _isFinished;

        public event Action OnDownloadComplete;

        public void Initialize(List<DownloadLoaderData> data)
        {
            StopAllCoroutines();
            _datas = data;
            _progress = 0f;
            _maxProgress = data.Sum(x => x.DownLoadTime);
            StartCoroutine(AnimateDownloads());
        }

        private void OnDisable() => StopAllCoroutines();

        private IEnumerator AnimateDownloads()
        {
            foreach (var data in _datas)
            {
                fileNameText.SetText(data.DownLoadFile);
                _isFinished = false;
                int dotCnt = 0;
                while (_isFinished)
                {
                    yield return _wait;
                    downloadNameText.SetText(data.DownLoadName);
                    for (int i = 0; i < (dotCnt % 3) + 1; i++)
                    {
                        downloadNameText.text += ".";
                    }
                }
            }
            OnDownloadComplete?.Invoke();
        }

        private IEnumerator DownloadTimer(float time)
        {
            yield return new WaitForSeconds(time);
            _isFinished = true;
        }
    }
}
