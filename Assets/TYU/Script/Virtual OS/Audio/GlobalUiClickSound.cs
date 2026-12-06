using System.Collections.Generic;
using SUNFISHH.Scripts.Player;
using TMPro;
using TYU.Script.Virtual_OS.DownloadPanel;
using TYU.Script.Virtual_OS.GgaturiTok;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Audio
{
    /// <summary>
    /// 시각적으로 눌림 반응이 보이는 UI(전환 효과가 있는 활성 Selectable, 토글 가능한 체크박스)를 클릭할 때만
    /// 지정된 클릭 효과음(clicksoundeffect.mp3)을 재생합니다.
    /// 바탕화면 앱, 작업표시줄 앱, 창/채팅창 드래그, 스크롤바, 빈 까투리톡 전송 칸, 전투 중 무기 발사는 제외합니다.
    /// </summary>
    public sealed class GlobalUiClickSound : MonoBehaviour
    {
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField, Range(0f, 1f)] private float volume = 0.85f;
        [SerializeField, Min(0f)] private float minInterval = 0.04f;

        private readonly List<RaycastResult> _raycastResults = new();
        private AudioSource _source;
        private float _lastPlayedAt = float.NegativeInfinity;
        private PlayerAgent _cachedPlayer;
        private int _playerLookupFrame = -1;

        public AudioClip ClickClip => clickClip;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.outputAudioMixerGroup = sfxGroup;
        }

        private void Update()
        {
            if (clickClip == null || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
                return;

            TryPlayForCurrentPointer();
        }

        public bool TryPlayForCurrentPointer()
        {
            if (clickClip == null || Mouse.current == null)
                return false;

            return TryPlayAtScreenPosition(Mouse.current.position.ReadValue());
        }

        public bool TryPlayAtScreenPosition(Vector2 screenPosition)
        {
            if (clickClip == null || _source == null)
                return false;

            float now = Time.unscaledTime;
            if (now - _lastPlayedAt < minInterval)
                return false;

            if (!HasInteractiveUiAt(screenPosition))
                return false;

            _lastPlayedAt = now;
            _source.PlayOneShot(clickClip, volume);
            return true;
        }

        private bool HasInteractiveUiAt(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            var data = new PointerEventData(eventSystem) { position = screenPosition };
            _raycastResults.Clear();
            eventSystem.RaycastAll(data, _raycastResults);
            if (_raycastResults.Count == 0)
                return false;

            GameObject top = _raycastResults[0].gameObject;
            if (top == null)
                return false;

            var selectable = top.GetComponentInParent<Selectable>();
            if (selectable != null)
                return ShouldPlayForSelectable(selectable);

            // 비전투 중 다운로드 패널 체크박스처럼 시각적으로 체크 상태가 토글되는 항목만 예외 허용
            if (!IsCombatInputActive())
            {
                var checkBox = top.GetComponentInParent<VirusCheckerBox>();
                if (checkBox != null && checkBox.isActiveAndEnabled && !checkBox.IsEssential)
                    return true;
            }

            return false;
        }

        private static bool ShouldPlayForSelectable(Selectable selectable)
        {
            if (!selectable.isActiveAndEnabled || !selectable.IsInteractable())
                return false;

            // 스크롤바(채팅창 드래그 등)와 텍스트 입력 칸은 버튼 눌림 대상에서 제외
            if (selectable is Scrollbar || selectable is InputField || selectable is TMP_InputField)
                return false;

            // 까투리톡 비어있는 전송 칸은 클릭음 제외
            var replyOption = selectable.GetComponentInParent<MessageSendingOption>();
            if (replyOption != null && !replyOption.CanUse)
                return false;

            return HasVisualPressFeedback(selectable);
        }

        private static bool HasVisualPressFeedback(Selectable selectable)
        {
            switch (selectable.transition)
            {
                case Selectable.Transition.ColorTint:
                    return selectable.targetGraphic != null;

                case Selectable.Transition.SpriteSwap:
                    if (selectable.targetGraphic == null)
                        return false;
                    var sprites = selectable.spriteState;
                    return sprites.pressedSprite != null
                        || sprites.highlightedSprite != null
                        || sprites.selectedSprite != null;

                case Selectable.Transition.Animation:
                    return selectable.animator != null;

                case Selectable.Transition.None:
                default:
                    return false;
            }
        }

        private bool IsCombatInputActive()
        {
            if (_playerLookupFrame != Time.frameCount)
            {
                _playerLookupFrame = Time.frameCount;
                if (_cachedPlayer == null || !_cachedPlayer.isActiveAndEnabled)
                    _cachedPlayer = FindAnyObjectByType<PlayerAgent>();
            }

            return _cachedPlayer != null
                && _cachedPlayer.isActiveAndEnabled
                && !_cachedPlayer.IsDead
                && !_cachedPlayer.InputLocked;
        }
    }
}
