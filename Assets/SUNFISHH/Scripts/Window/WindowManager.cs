using System;
using System.Collections.Generic;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using TYU.Script;
using TYU.Script.Virtual_OS.GgaturiTok;
using UnityEngine;

public class WindowManager : MonoSingleton<WindowManager>
{
    [SerializeField] private Transform windowParent;
    private Dictionary<MakeNewDownLoadPanel, AbstractWindow> _downloadDict = new();

    private void Awake()
    {
        if (!MakeSingleton()) return;
        EventBus<MakeNewDownLoadPanel>.Subscribe(MakeNewWindow);
        EventBus<MakeNewErrorMessage>.Subscribe(MakeNewErrorMessage);
        EventBus<MakeNewWindow>.Subscribe(MakeNewNormalWindow);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EventBus<MakeNewDownLoadPanel>.Unsubscribe(MakeNewWindow);
        EventBus<MakeNewErrorMessage>.Unsubscribe(MakeNewErrorMessage);
        EventBus<MakeNewWindow>.Unsubscribe(MakeNewNormalWindow);
    }

    private void MakeNewWindow(MakeNewDownLoadPanel data)
    {
        if (_downloadDict.TryGetValue(data, out var window))
        {
            try
            {
                Destroy(window.gameObject);
            }
            catch (MissingReferenceException)
            {
                return;
            }
        }

        _downloadDict[data] = Instantiate(data.Data, windowParent);
        _downloadDict[data].OpenCheck(true);
    }

    private void MakeNewErrorMessage(MakeNewErrorMessage data)
    {
        SoundManager.Play(SoundType.Error);

    }

    private void MakeNewNormalWindow(MakeNewWindow data)
    {
        var window = Instantiate(data.Data, windowParent);
        window.OpenCheck(true);
    }
}


//이벤트용
public class MakeNewErrorMessage
{
    
}

public class MakeNewWindow
{
    public MakeNewWindow(AbstractWindow window)
    {
        Data = window;
    }
    public AbstractWindow Data { get; private set; }
}
