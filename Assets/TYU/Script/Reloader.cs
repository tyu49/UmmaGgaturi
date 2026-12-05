using System;
using System.Collections.Generic;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Mail;
using UnityEngine;
using UnityEngine.EventSystems;

public class Reloader : MonoBehaviour
{
    [SerializeField] private List<EventChannelSO> channels;

    private void OnDestroy()
    {
        foreach (var channel in channels)
            channel.Clear();
    }
}
