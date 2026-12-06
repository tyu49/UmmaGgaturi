using System.Collections;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using TYU.Script.Virtual_OS.Application;
using TYU.Script.Virtual_OS.Combat;
using TYU.Script.Virtual_OS.Mail;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ForthStageSequence : MonoBehaviour, IStageDefeatHandler
    {
        private const int StageNumberConst = 4;

        int IStageDefeatHandler.StageNumber => StageNumberConst;
        bool IStageDefeatHandler.CanHandleDefeat => _chatCleared && !_recovered && !ILoveYouGameBattle.HasActiveBattle;

        [SerializeField] private MainGgaturi chat;
        [SerializeField] private MailPage conversationTab;
        [SerializeField] private CanvasGroup conversation;
        [SerializeField] private CanvasGroup history;
        [SerializeField] private ILoveYouChatContacts contacts;
        [SerializeField] private ScrollRect originalScroll;
        [SerializeField] private ILoveYouChatOverlay overlayPrefab;
        [SerializeField] private MessageSO[] incomingMessages;
        [SerializeField] private MessageSO attachment;
        [SerializeField] private MessageSO recoveryMessage;

        private bool _introRequested;
        private int _incomingCount;
        private Button _attachmentButton;
        private bool _chatCleared;
        private bool _recovered;
        private bool _recoveryCompletedPublished;
        private MessageSO _nextRecoveryMessage;
        private Coroutine _intro;
        private Coroutine _infection;
        private ILoveYouChatOverlay _overlay;
        private Image _restoreBlackout;
        private ApplicationManager _battleApplications;
        private CanvasState _conversationState;
        private CanvasState _historyState;
        private GameObject _previousSelection;
        private Vector2 _scrollPosition;
        private bool _wasAtBottom;

        private void Awake()
        {
            EventBus<Stage3ModelTransferCompleted>.Subscribe(OnModelTransferCompleted);
            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
            EventBus<CombatEndEvent>.Subscribe(TestMessageArrival);
        }

        private void OnEnable()
        {
            CombatDefeatCoordinator.Register(this);
            TryDeliverMessages();
            if (_nextRecoveryMessage != null)
                StartCoroutine(DeliverRecoveryMessages(waitBeforeNext: true));
        }

        private void OnDisable()
        {
            CombatDefeatCoordinator.Unregister(this);
            StopAllCoroutines();
            _intro = null;
            _infection = null;
            RestoreConversation();
            RemoveRestoreBlackout();
        }

        private void OnDestroy()
        {
            EventBus<Stage3ModelTransferCompleted>.Unsubscribe(OnModelTransferCompleted);
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            EventBus<CombatEndEvent>.Unsubscribe(TestMessageArrival);
        }

        private void OnModelTransferCompleted(Stage3ModelTransferCompleted _) => ShowIncomingMessages();

        private void OnCombatEnded(CombatEndEvent combat)
        {
            if (combat.Stage != StageNumberConst || !_chatCleared || _recovered)
                return;

            // 패배(IsClear == false)는 CombatDefeatCoordinator가 3초 즉시 암전 후 RestorePreBattleState()로 복원합니다.
            if (combat.IsClear)
                RestoreChat();
        }

        void IStageDefeatHandler.OnDefeatStarted()
        {
            var player = FindAnyObjectByType<PlayerAgent>();
            if (player != null)
                player.InputLocked = true;

            var boss = FindAnyObjectByType<Boss_ILOVEYOU>();
            if (boss != null)
                boss.StopPatterns();
        }

        void IStageDefeatHandler.RestorePreBattleState()
        {
            RestoreFromDefeat();
        }

        internal void RestoreFromDefeat()
        {
            RestoreConversation();
            Cursor.visible = true;
        }

        public void ShowIncomingMessages()
        {
            _introRequested = true;
            TryDeliverMessages();
        }

        [ContextMenu("Test ILOVEYOU Message Arrival")]
        private void TestMessageArrival(CombatEndEvent dd)
        {
            if (!dd.IsClear || dd.Stage != 2) return;
            if (!UnityEngine.Application.isPlaying)
                return;

            chat.OpenWindow();
            chat.BringToFront();
            ShowIncomingMessages();
        }

        private void TryDeliverMessages()
        {
            if (_introRequested && isActiveAndEnabled && _intro == null && _attachmentButton == null)
                _intro = StartCoroutine(DeliverMessages());
        }

        private IEnumerator DeliverMessages()
        {
            yield return null;
            conversationTab.TryShow();
            while (_incomingCount < incomingMessages.Length)
            {
                chat.AppendMessage(incomingMessages[_incomingCount++]);
                SoundManager.Play(SoundType.ChatReceive);
                ScrollToLatest(originalScroll);
                yield return new WaitForSecondsRealtime(0.55f);
            }

            _attachmentButton = chat.AppendMessage(attachment).GetComponentInChildren<Button>();
            SoundManager.Play(SoundType.ChatReceive);
            _attachmentButton.onClick.AddListener(PlayInfection);
            ScrollToLatest(originalScroll);
            _intro = null;
        }

        private void PlayInfection()
        {
            if (_infection == null && _overlay == null && !_recovered && isActiveAndEnabled)
                _infection = StartCoroutine(InfectConversation());
        }

        private IEnumerator InfectConversation()
        {
            EventBus<ILoveYouInfectionStarted>.Publish(new ILoveYouInfectionStarted());
            _conversationState = new CanvasState(conversation);
            _historyState = new CanvasState(history);
            _scrollPosition = originalScroll.content.anchoredPosition;
            _wasAtBottom = originalScroll.verticalNormalizedPosition <= 0.01f;
            originalScroll.StopMovement();
            _conversationState.LockInput();
            _historyState.LockInput();

            var input = EventSystem.current;
            _previousSelection = input == null ? null : input.currentSelectedGameObject;
            if (_previousSelection != null && _previousSelection.transform.IsChildOf(transform))
                input.SetSelectedGameObject(null);
            else
                _previousSelection = null;

            if (contacts != null)
                contacts.BeginInfection();

            yield return new WaitForSecondsRealtime(0.7f);

            _overlay = Instantiate(overlayPrefab, conversation.transform.parent, false);
            _overlay.transform.SetSiblingIndex(conversation.transform.GetSiblingIndex() + 1);
            conversation.alpha = 0f;
            _overlay.SetHistory(incomingMessages, attachment);
            for (int i = 0; i < 12; i++)
            {
                _overlay.AppendInfectedMessage(i);
                SoundManager.Play(SoundType.ChatReceive);
                yield return new WaitForSecondsRealtime(i < 4 ? 0.34f : 0.15f);
            }

            const float corruptionInterval = 0.28f;
            const float brokenTextDuration = 0.12f;
            for (int i = 0; i < 7; i++)
            {
                _overlay.ShowCorruption(i);
                SoundManager.Play(SoundType.GlitchShort);
                if (i % 2 == 0)
                {
                    yield return new WaitForSecondsRealtime(corruptionInterval);
                    continue;
                }

                _overlay.CorruptWarningText(i / 2);
                yield return new WaitForSecondsRealtime(brokenTextDuration);
                _overlay.RestoreWarningText();
                yield return new WaitForSecondsRealtime(corruptionInterval - brokenTextDuration);
            }

            _infection = null;
            ClearChat();
            _battleApplications = ApplicationManager.Instance;
            if (_battleApplications != null)
                _battleApplications.EnterBattleWindowMode(chat);

            chat.LockBattleWindow(_overlay.BattleArea);

            // MaxWindow() 트윈(0.05s)이 완료된 뒤 최종 BattleArea 크기로 Stage 4 보스전을 시작합니다.
            yield return new WaitForSecondsRealtime(0.08f);
            if (_overlay != null && _chatCleared && !_recovered)
            {
                chat.SyncBattleRange();
                EventBus<ILoveYouBattleReady>.Publish(new ILoveYouBattleReady(this, chat, chat.BattleRange, _overlay.BattleArea));
            }
        }

        [ContextMenu("Clear ILOVEYOU Chat")]
        public void ClearChat()
        {
            if (_overlay == null || _chatCleared)
                return;

            if (_infection != null)
            {
                StopCoroutine(_infection);
                _infection = null;
            }

            _chatCleared = true;
            _overlay.RevealArena();
        }

        [ContextMenu("Restore ILOVEYOU Chat")]
        public void RestoreChat()
        {
            if (!_chatCleared || _recovered)
                return;

            _recovered = true;
            if (_attachmentButton != null)
                _attachmentButton.interactable = false;
            _nextRecoveryMessage = recoveryMessage;
            StartCoroutine(PlayRestoreTransition());
        }

        private IEnumerator PlayRestoreTransition()
        {
            _restoreBlackout = CreateRestoreBlackout();
            var flashInterval = new WaitForSecondsRealtime(0.2f);
            for (int flash = 0; flash < 2; flash++)
            {
                _restoreBlackout.color = Color.black;
                yield return flashInterval;
                _restoreBlackout.color = Color.clear;
                yield return flashInterval;
            }

            _restoreBlackout.color = Color.black;
            RestoreConversation();
            yield return new WaitForSecondsRealtime(2f);

            RemoveRestoreBlackout();
            StartCoroutine(DeliverRecoveryMessages(waitBeforeNext: false));
        }

        private Image CreateRestoreBlackout()
        {
            var rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            var blackout = new GameObject("ILOVEYOU Restore Blackout", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(Image));
            blackout.layer = rootCanvas.gameObject.layer;
            var rect = (RectTransform)blackout.transform;
            rect.SetParent(rootCanvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layer = blackout.GetComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingLayerID = rootCanvas.sortingLayerID;
            layer.sortingOrder = short.MaxValue;
            return blackout.GetComponent<Image>();
        }

        private void RemoveRestoreBlackout()
        {
            if (_restoreBlackout == null)
                return;

            _restoreBlackout.gameObject.SetActive(false);
            Destroy(_restoreBlackout.gameObject);
            _restoreBlackout = null;
        }

        private IEnumerator DeliverRecoveryMessages(bool waitBeforeNext)
        {
            while (_nextRecoveryMessage != null)
            {
                if (waitBeforeNext)
                    yield return new WaitForSecondsRealtime(0.5f);

                var message = _nextRecoveryMessage;
                _nextRecoveryMessage = message.NextMessage;
                chat.AppendMessage(message);
                SoundManager.Play(SoundType.ChatReceive);
                if (_wasAtBottom)
                    ScrollToLatest(originalScroll);

                waitBeforeNext = true;
            }

            if (_recovered && !_recoveryCompletedPublished)
            {
                _recoveryCompletedPublished = true;
                EventBus<Stage4RecoveryCompleted>.Publish(new Stage4RecoveryCompleted());
            }
        }

        private void RestoreConversation()
        {
            _chatCleared = false;
            if (_overlay != null)
            {
                _overlay.gameObject.SetActive(false);
                Destroy(_overlay.gameObject);
                _overlay = null;
            }

            if (_conversationState.Restore())
                originalScroll.content.anchoredPosition = _scrollPosition;
            _historyState.Restore();
            if (contacts != null)
                contacts.RestorePrider();

            _conversationState = default;
            _historyState = default;

            if (chat != null)
                chat.UnlockBattleWindow();

            if (_battleApplications != null)
                _battleApplications.ExitBattleWindowMode(chat);
            _battleApplications = null;

            var input = EventSystem.current;
            if (_previousSelection != null && _previousSelection.activeInHierarchy && input != null && input.currentSelectedGameObject == null)
            {
                var selectable = _previousSelection.GetComponent<Selectable>();
                if (selectable == null || selectable.IsInteractable())
                    input.SetSelectedGameObject(_previousSelection);
            }
            _previousSelection = null;
        }

        internal static void ScrollToLatest(ScrollRect scroll)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 0f;
        }

        private readonly struct CanvasState
        {
            private readonly CanvasGroup _group;
            private readonly float _alpha;
            private readonly bool _interactable;
            private readonly bool _blocksRaycasts;

            public CanvasState(CanvasGroup group)
            {
                _group = group;
                _alpha = group.alpha;
                _interactable = group.interactable;
                _blocksRaycasts = group.blocksRaycasts;
            }

            public void LockInput()
            {
                _group.interactable = false;
                _group.blocksRaycasts = false;
            }

            public bool Restore()
            {
                if (_group == null)
                    return false;

                _group.alpha = _alpha;
                _group.interactable = _interactable;
                _group.blocksRaycasts = _blocksRaycasts;
                return true;
            }
        }
    }

    public sealed class Stage3ModelTransferCompleted { }

    /// <summary>
    /// Stage 4(ILOVEYOU) 감염 연출이 시작될 때 발행됩니다 (노이즈 사운드 시작 트리거).
    /// </summary>
    public sealed class ILoveYouInfectionStarted { }

    /// <summary>
    /// Stage 4(ILOVEYOU) 격파 후 복구 대화가 모두 출력 완료되었을 때 발행됩니다.
    /// </summary>
    public sealed class Stage4RecoveryCompleted { }

    public sealed class ILoveYouBattleReady
    {
        public ILoveYouBattleReady(ForthStageSequence sequence, MainGgaturi chat, BoxCollider2D battleRange, RectTransform battleArea)
        {
            Sequence = sequence;
            Chat = chat;
            BattleRange = battleRange;
            BattleArea = battleArea;
        }

        public ForthStageSequence Sequence { get; }
        public MainGgaturi Chat { get; }
        public BoxCollider2D BattleRange { get; }
        public RectTransform BattleArea { get; }
    }
}
