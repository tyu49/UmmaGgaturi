using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using TYU.Script;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using TYU.Script.Virtual_OS.Virus.BonjiBuddy;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    public sealed class BonziDialogTest : MonoBehaviour
    {
        [SerializeField] private BonziBuddySequence sequence;
        [SerializeField] private StageFlow flow;
        [SerializeField] private EventChannelSO channel;

        private readonly List<(CanvasGroup Group, float Alpha, bool Blocks)> _hidden = new();
        private PlayerAgent _player;
        private bool _cursorVisible;
        private BonziPresenter _presenter;

        private void OnEnable()
        {
            if (channel != null) channel.AddListener<FirstStageBattle>(Begin);
        }

        private void OnDisable()
        {
            if (channel != null) channel.RemoveListener<FirstStageBattle>(Begin);
        }

        private void Start()
        {
            if (sequence == null || flow == null) return;

            var own = sequence.GetComponentInParent<Canvas>(true);
            var ownRoot = own != null ? own.rootCanvas : null;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas == ownRoot) continue;
                if (!canvas.TryGetComponent(out CanvasGroup group)) group = canvas.gameObject.AddComponent<CanvasGroup>();
                _hidden.Add((group, group.alpha, group.blocksRaycasts));
                group.alpha = 0f;
                group.blocksRaycasts = false;
            }

            _player = FindAnyObjectByType<PlayerAgent>();
            if (_player != null) _player.InputLocked = true;
            _cursorVisible = Cursor.visible;
            Cursor.visible = true;
            _presenter = BonziPresenter.Attach();
            sequence.PlaySequence();
        }

        private void Begin(FirstStageBattle e)
        {
            foreach (var (group, alpha, blocks) in _hidden)
            {
                if (group == null) continue;
                group.alpha = alpha;
                group.blocksRaycasts = blocks;
            }
            _hidden.Clear();

            if (_player != null) _player.InputLocked = false;
            Cursor.visible = _cursorVisible;
            if (_presenter != null) _presenter.Hide();
            flow.StartBattle();
        }
    }
}
