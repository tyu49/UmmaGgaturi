using SUNFISHH.Scripts.Enemy;
using SUNFISHH.Scripts.Player;
using SUNFISHH.Scripts.System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ILoveYouBattleTest : MonoBehaviour
    {
        private const int Stage = 4;

        [SerializeField] private Camera battleCamera;
        [SerializeField] private RectTransform roundTemplate;
        [SerializeField] private TMP_Text patternLabel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultLabel;

        [Header("KKaturiTalk Battle Space")]
        [SerializeField] private MainGgaturi chatWindow;
        [SerializeField] private CanvasGroup conversation;
        [SerializeField] private CanvasGroup history;
        [SerializeField] private ILoveYouChatOverlay chatOverlayPrefab;
        [SerializeField] private BoxCollider2D battleRange;

        private RectTransform _round;
        private BoxCollider2D _range;
        private Boss_ILOVEYOU _boss;
        private PlayerAgent _player;
        private ILoveYouChatOverlay _chatOverlay;
        private Vector2Int _screenSize;
        private bool _previousCursorVisibility;

        private void Awake()
        {
            _previousCursorVisibility = Cursor.visible;
            if (chatWindow != null && chatWindow.TryGetComponent<ForthStageSequence>(out var sequence))
                sequence.enabled = false;
        }

        private void OnEnable() => EventBus<CombatEndEvent>.Subscribe(ShowResult);

        private void Start() => RestartBattle();

        private void Update()
        {
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height)
                UpdateArenaSize();

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                RestartBattle();
        }

        private void OnDisable()
        {
            EventBus<CombatEndEvent>.Unsubscribe(ShowResult);
            RemoveRound();
            RestoreChatOverlay();
            Cursor.visible = _previousCursorVisibility;
        }

        public void RestartBattle()
        {
            RemoveRound();
            resultPanel.SetActive(false);

            PrepareKkaturiTalkArena();

            // The template and player stay inactive until the arena is sized and linked.
            _round = Instantiate(roundTemplate, roundTemplate.parent, false);
            _round.name = "Active Battle";
            _round.SetAsLastSibling();
            if (_round.parent != null && chatWindow != null && _round.parent != chatWindow.transform.parent)
                _round.parent.SetAsLastSibling();
            if (resultPanel != null && resultPanel.transform.parent == _round.parent)
                resultPanel.transform.SetAsLastSibling();

            // 까투리톡 전투 공간이 연결되어 있으면 실제 까투리톡 Battle Range를 사용하고 임시 흰 Arena는 숨깁니다.
            if (battleRange != null)
            {
                _range = battleRange;
                var legacyArena = _round.Find("Chat Arena");
                if (legacyArena != null)
                    legacyArena.gameObject.SetActive(false);
            }
            else
            {
                _range = _round.GetComponentInChildren<BoxCollider2D>(true);
            }

            _player = _round.GetComponentInChildren<PlayerAgent>(true);
            _boss = _round.GetComponentInChildren<Boss_ILOVEYOU>(true);
            UpdateArenaSize();
            _round.gameObject.SetActive(true);
            _player.gameObject.SetActive(true);
            Cursor.visible = false;

            var arena = AbstractAgent.GetWorldRect(_range);
            _boss.SetPosition(new Vector2(arena.center.x, Mathf.Lerp(arena.yMin, arena.yMax, 0.72f)));
            _player.transform.position = new Vector3(arena.center.x, Mathf.Lerp(arena.yMin, arena.yMax, 0.28f), _round.position.z);
            _boss.PatternStarted += ShowPattern;
            if (!_boss.BeginBattle(_range, _player))
            {
                patternLabel.text = "전투 시작 실패";
                ShowResult("전투 설정을 확인하세요");
            }
        }

        private void PrepareKkaturiTalkArena()
        {
            if (chatWindow == null)
                return;

            RestoreChatOverlay();
            chatWindow.gameObject.SetActive(true);

            if (conversation != null)
            {
                conversation.alpha = 0f;
                conversation.interactable = false;
                conversation.blocksRaycasts = false;
            }

            if (history != null)
            {
                history.interactable = false;
                history.blocksRaycasts = false;
                if (history.TryGetComponent<ILoveYouChatContacts>(out var contacts))
                    contacts.BeginInfection();
            }

            if (chatOverlayPrefab != null && conversation != null)
            {
                _chatOverlay = Instantiate(chatOverlayPrefab, conversation.transform.parent, false);
                _chatOverlay.transform.SetSiblingIndex(conversation.transform.GetSiblingIndex() + 1);
                _chatOverlay.RevealArena();
                chatWindow.LockBattleWindow(_chatOverlay.BattleArea);
            }
        }

        private void RestoreChatOverlay()
        {
            if (_chatOverlay != null)
            {
                _chatOverlay.gameObject.SetActive(false);
                Destroy(_chatOverlay.gameObject);
                _chatOverlay = null;
            }

            if (chatWindow != null)
                chatWindow.UnlockBattleWindow();
        }

        private void UpdateArenaSize()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            var rootCanvas = GetComponent<Canvas>();
            bool isCameraCanvas = rootCanvas != null && rootCanvas.renderMode == RenderMode.ScreenSpaceCamera && battleCamera != null;
            if (isCameraCanvas)
            {
                // Camera 모드 캔버스일 때만 월드 단위를 화면 픽셀과 맞춥니다. Overlay 모드에서는 RectTransform 자체가 픽셀 좌표계입니다.
                battleCamera.orthographicSize = _screenSize.y * 0.5f;
                battleCamera.transform.position = new Vector3(_screenSize.x * 0.5f, _screenSize.y * 0.5f, -100f);
            }

            Canvas.ForceUpdateCanvases();
            if (_range == null)
                return;

            if (_chatOverlay != null && _chatOverlay.BattleArea != null)
            {
                var area = _chatOverlay.BattleArea;
                var boxTransform = _range.transform;
                var rect = area.rect;
                Vector2 min = boxTransform.InverseTransformPoint(area.TransformPoint(rect.min));
                Vector2 max = boxTransform.InverseTransformPoint(area.TransformPoint(rect.max));
                _range.size = max - min;
                _range.offset = (min + max) * 0.5f;
                _range.enabled = true;
            }
            else
            {
                var area = (RectTransform)_range.transform;
                _range.size = area.rect.size;
                _range.offset = area.rect.center;
            }

            Physics2D.SyncTransforms();
        }

        private void RemoveRound()
        {
            if (_round == null)
                return;

            if (_boss != null)
                _boss.PatternStarted -= ShowPattern;

            _round.gameObject.SetActive(false);
            Destroy(_round.gameObject);
            _round = null;
            _range = null;
            _player = null;
            _boss = null;
        }

        private void ShowPattern(ILoveYouAttackPattern pattern)
        {
            string mainName = GetPatternDisplayName(pattern);
            if (_boss != null && _boss.ActiveConcurrentPattern != null && _boss.ActiveConcurrentPattern != pattern)
                patternLabel.text = $"{mainName} + {GetPatternDisplayName(_boss.ActiveConcurrentPattern)}";
            else
                patternLabel.text = mainName;
        }

        private static string GetPatternDisplayName(ILoveYouAttackPattern pattern) => pattern switch
        {
            LoveLetterVolleyPattern => "러브 레터 5연사",
            InfectedMessageDuplicationPattern => "감염 메시지 복제",
            RedBubbleRushPattern => "붉은 말풍선 돌진",
            ChatCorruptionPattern => "대화창 오염",
            AutoSendFloodPattern => "자동 전송 메시지 폭주",
            _ => pattern != null ? pattern.name : ""
        };

        private void ShowResult(CombatEndEvent result)
        {
            if (result.Stage != Stage || _player == null)
                return;

            patternLabel.text = "전투 종료";
            ShowResult(result.IsClear ? "ILOVEYOU 격파" : "안정성 소진");
        }

        private void ShowResult(string message)
        {
            _player.InputLocked = true;
            if (_boss != null)
                _boss.StopPatterns();

            resultLabel.text = message;
            resultPanel.SetActive(true);
            Cursor.visible = true;
        }
    }
}
