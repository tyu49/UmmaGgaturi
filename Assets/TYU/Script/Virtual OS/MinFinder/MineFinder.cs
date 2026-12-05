using System.Collections.Generic;
using SUNFISHH.Scripts;
using TMPro;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.MinFinder;
using UnityEngine;

public class MineFinder : AbstractWindow
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private List<Mine> mineList;
    [SerializeField] private EventChannelSO firstStageEvent;
    [SerializeField] private bool startOnSceneLoad;
    [SerializeField, Min(0)] private int columns;
    [SerializeField, Min(0)] private int mineCount = 40;
    [SerializeField] private TextMeshProUGUI mineCounter;
    [SerializeField] private TextMeshProUGUI timer;

    private int _unrevealedSafeCells;
    private int _flags;
    private bool _initialized;
    private bool _roundOver;
    private bool _timerRunning;
    private float _elapsed;

    protected override void Awake()
    {
        base.Awake();
        firstStageEvent?.AddListener<FirstStageBattle>(StartBattle);
        firstStageEvent?.AddListener<FirstStageBattleEnd>(EndBattle);
    }

    private void Start()
    {
        if (!startOnSceneLoad)
            return;

        if (!_initialized)
            RestartRound();

        OpenCheck(true);
    }

    private void Update()
    {
        if (!_timerRunning || timer == null)
            return;

        int before = Mathf.FloorToInt(_elapsed);
        _elapsed = Mathf.Min(_elapsed + Time.deltaTime, 999f);
        int seconds = Mathf.FloorToInt(_elapsed);
        if (seconds != before)
            timer.text = seconds.ToString("D3");
    }

    private void OnDestroy()
    {
        firstStageEvent?.RemoveListener<FirstStageBattle>(StartBattle);
        firstStageEvent?.RemoveListener<FirstStageBattleEnd>(EndBattle);
    }

    private void StartBattle(FirstStageBattle data)
    {
            group.blocksRaycasts = true;
    }

    private void EndBattle(FirstStageBattleEnd data)
    {
            group.blocksRaycasts = false;
    }

    [ContextMenu("test")]
    public override void OnOpen()
    {
        RestartRound();
    }

    public void RestartRound()
    {
        if (mineList == null || mineList.Count == 0)
            return;

        _initialized = true;
        _roundOver = false;
        _timerRunning = false;
        _elapsed = 0f;
        _flags = 0;

        if (columns > 0)
            for (int i = 0; i < mineList.Count; i++)
                mineList[i].BindToBoard(this, i);

        var candidates = new List<Mine>(mineList);
        int total = Mathf.Clamp(mineCount, 0, candidates.Count - 1);
        _unrevealedSafeCells = candidates.Count - total;
        for (int i = 0; i < total; i++)
        {
            int index = Random.Range(0, candidates.Count);
            candidates[index].Initialize(true);
            candidates.RemoveAt(index);
        }
        foreach (var cell in candidates)
            cell.Initialize(false);

        UpdateMineCounter();
        if (timer != null)
            timer.SetText("000");
    }

    internal void ToggleFlag(int index)
    {
        var cell = mineList[index];
        if (_roundOver || cell.IsRevealed)
            return;

        cell.SetFlag(!cell.IsFlagged);
        _flags += cell.IsFlagged ? 1 : -1;
        UpdateMineCounter();
    }

    internal void Reveal(int index)
    {
        var first = mineList[index];
        if (_roundOver || first.IsFlagged || first.IsRevealed)
            return;

        _timerRunning = true;
        if (first.IsBomb)
        {
            foreach (var cell in mineList)
                if (cell.IsBomb)
                    cell.Reveal(0);
            EndRound();
            return;
        }

        var pending = new Queue<int>();
        pending.Enqueue(index);
        while (pending.Count > 0)
        {
            int next = pending.Dequeue();
            var cell = mineList[next];
            if (cell.IsRevealed || cell.IsFlagged || cell.IsBomb)
                continue;

            int adjacentMines = 0;
            foreach (int neighbour in Neighbours(next))
                if (mineList[neighbour].IsBomb)
                    adjacentMines++;

            cell.Reveal(adjacentMines);
            _unrevealedSafeCells--;
            if (adjacentMines == 0)
                foreach (int neighbour in Neighbours(next))
                    if (!mineList[neighbour].IsRevealed && !mineList[neighbour].IsFlagged)
                        pending.Enqueue(neighbour);
        }

        if (_unrevealedSafeCells == 0)
            EndRound();
    }

    private IEnumerable<int> Neighbours(int index)
    {
        int row = index / columns;
        int column = index % columns;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;
                int x = column + dx;
                int y = row + dy;
                int neighbour = y * columns + x;
                if (x >= 0 && x < columns && y >= 0 && neighbour < mineList.Count)
                    yield return neighbour;
            }
        }
    }

    private void EndRound()
    {
        _roundOver = true;
        _timerRunning = false;
    }

    private void UpdateMineCounter()
    {
        if (mineCounter != null)
            mineCounter.text = Mathf.Max(0, Mathf.Min(mineCount, mineList.Count - 1) - _flags).ToString("D3");
    }

    public override void OnClose()
    {
        base.OnClose();
    }
}

public class FirstStageBattle : GameEvent
{
}
public class FirstStageBattleEnd : GameEvent
{
}
