using System;
using System.Collections.Generic;
using SUNFISHH.Scripts;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.MinFinder;
using UnityEngine;
using Random = UnityEngine.Random;

public class FirstStageBattle : GameEvent
{
    
}
public class FirstStageBattleEnd : GameEvent
{
    
}
public class MineFinder : AbstractWindow
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private List<Mine> mineList;
    [SerializeField ]private EventChannelSO firstBattleEvent;

    protected override void Awake()
    {
        base.Awake();
        firstBattleEvent.AddListener<FirstStageBattle>(StartBattle);
        firstBattleEvent.AddListener<FirstStageBattleEnd>(EndBattle);
    }

    private void OnDestroy()
    {
        firstBattleEvent.RemoveListener<FirstStageBattle>(StartBattle);
        firstBattleEvent.RemoveListener<FirstStageBattleEnd>(EndBattle);
    }

    private void StartBattle(GameEvent data)
    {
        OpenCheck(true);
        group.blocksRaycasts = true;
    }

    private void EndBattle(GameEvent data)
    {
        group.blocksRaycasts = false;
    }
    
    [ContextMenu("test")]
    protected override void Setting()
    {
        base.Setting();
        var mines = new List<Mine>(mineList);
        for (int i = 0; i < 40; i++)
        {
            var idx = Random.Range(0, mines.Count);
            mines[idx].Initialize(true);
            mines.RemoveAt(idx);
        }
        foreach (var mine in mines)
        {
            mine.Initialize(false);
        }
    }
    public override void OnClose()
    {
        base.OnClose();
    }
}
