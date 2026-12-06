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

        private RectTransform _round;
        private BoxCollider2D _range;
        private Boss_ILOVEYOU _boss;
        private PlayerAgent _player;
        private Vector2Int _screenSize;
        private bool _previousCursorVisibility;

        private void Awake() => _previousCursorVisibility = Cursor.visible;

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
            Cursor.visible = _previousCursorVisibility;
        }

        public void RestartBattle()
        {
            RemoveRound();
            resultPanel.SetActive(false);

            // The template and player stay inactive until the arena is sized and linked.
            _round = Instantiate(roundTemplate, roundTemplate.parent, false);
            _round.name = "Active Battle";
            _range = _round.GetComponentInChildren<BoxCollider2D>(true);
            _player = _round.GetComponentInChildren<PlayerAgent>(true);
            _boss = _round.GetComponentInChildren<Boss_ILOVEYOU>(true);
            UpdateArenaSize();
            _round.gameObject.SetActive(true);
            _player.gameObject.SetActive(true);
            Cursor.visible = false;

            var arena = AbstractAgent.GetWorldRect(_range);
            _boss.SetPosition(new Vector2(arena.center.x, Mathf.Lerp(arena.yMin, arena.yMax, 0.76f)));
            _boss.PatternStarted += ShowPattern;
            if (!_boss.BeginBattle(_range, _player))
            {
                patternLabel.text = "전투 시작 실패";
                ShowResult("전투 설정을 확인하세요");
            }
        }

        private void UpdateArenaSize()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            // PlayerAgent reads the mouse in pixels, so camera world units match screen pixels.
            battleCamera.orthographicSize = _screenSize.y * 0.5f;
            battleCamera.transform.position = new Vector3(_screenSize.x * 0.5f, _screenSize.y * 0.5f, -100f);
            Canvas.ForceUpdateCanvases();
            if (_range == null)
                return;

            var area = (RectTransform)_range.transform;
            _range.size = area.rect.size;
            _range.offset = area.rect.center;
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
