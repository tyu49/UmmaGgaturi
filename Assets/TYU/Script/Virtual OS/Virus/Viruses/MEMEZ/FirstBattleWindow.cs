using System;
using SUNFISHH.Scripts;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;

public sealed class FirstStageBattle : GameEvent
{
    private readonly RectTransform[] _windows;

    public FirstStageBattle(RectTransform[] windows) => _windows = windows;

    public bool Includes(AbstractWindow window) => Array.IndexOf(_windows, window.transform) >= 0;
}

public sealed class FirstStageBattleEnd : GameEvent
{
    public FirstStageBattleEnd(FirstStageBattle battle) => Battle = battle;

    public FirstStageBattle Battle { get; }
}

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    [RequireComponent(typeof(CanvasGroup), typeof(AbstractWindow))]
    public sealed class FirstBattleWindow : MonoBehaviour
    {
        [SerializeField] private EventChannelSO firstBattle;

        private AbstractWindow _window;
        private CanvasGroup _visibility;

        private void Awake()
        {
            _window = GetComponent<AbstractWindow>();
            _visibility = GetComponent<CanvasGroup>();
            SetVisible(false);
        }

        private void OnEnable()
        {
            firstBattle.AddListener<FirstStageBattle>(Open);
            firstBattle.AddListener<FirstStageBattleEnd>(Close);
        }

        private void OnDisable()
        {
            firstBattle.RemoveListener<FirstStageBattle>(Open);
            firstBattle.RemoveListener<FirstStageBattleEnd>(Close);
        }

        private void Open(FirstStageBattle battle)
        {
            if (!battle.Includes(_window))
                return;

            SetVisible(true);
            _window.OnOpen();
        }

        private void Close(FirstStageBattleEnd result)
        {
            if (!result.Battle.Includes(_window))
                return;

            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            _window.OpenCheck(visible);
            _visibility.alpha = visible ? 1f : 0f;
            _visibility.interactable = visible;
            _visibility.blocksRaycasts = visible;
        }
    }
}
