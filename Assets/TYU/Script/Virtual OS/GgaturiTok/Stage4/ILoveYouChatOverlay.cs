using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public sealed class ILoveYouChatOverlay : MonoBehaviour
    {
        private const string LoveMessage = "사랑해 <color=#AE3157>♥</color>";

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TokMessage playerMessage;
        [SerializeField] private TokMessage receivedMessage;
        [SerializeField] private TMP_Text girlfriendHeader;
        [SerializeField] private Graphic portrait;
        [SerializeField] private RectTransform portraitNoise;
        [SerializeField] private GameObject corruption;
        [SerializeField] private TMP_Text warning;
        [SerializeField] private TMP_Text warningShadow;

        private readonly List<TMP_Text> _messageLabels = new();
        private static readonly Vector2[] GlitchOffsets =
        {
            new(-5f, 1f), new(7f, -2f), new(-3f, 2f), new(4f, -1f)
        };
        private static readonly string[] BrokenWarningFrames =
        {
            "I L0V/ Y#U", "I L#VE Y/U", "I /OV3 Y0_"
        };

        private Color _portraitColor;
        private string _warningText;

        internal RectTransform BattleArea => (RectTransform)scroll.transform.parent;

        private void Awake()
        {
            if (girlfriendHeader != null)
                ILoveYouChatContacts.AddHeartTo(girlfriendHeader);

            _portraitColor = portrait.color;
            _warningText = warning.text;
        }

        public void SetHistory(MessageSO[] history, MessageSO attachment)
        {
            foreach (var message in history)
                AddMessage(receivedMessage, message.Text);
            AddMessage(receivedMessage, attachment.Text);
            ForthStageSequence.ScrollToLatest(scroll);
        }

        public void AppendInfectedMessage(int index)
        {
            var label = AddMessage(playerMessage, index < 5 ? LoveMessage : index % 2 == 0 ? LoveMessage + " // ERR_04" : "사ㄹ//해 ♥ [!]");
            if (index >= 5)
            {
                label.color = new Color32(164, 24, 51, 255);
                label.characterSpacing = index % 3;
            }

            ForthStageSequence.ScrollToLatest(scroll);
        }

        public void ShowCorruption(int tick)
        {
            corruption.SetActive(true);
            portraitNoise.gameObject.SetActive(true);
            bool pulse = tick % 2 == 0;

            portrait.color = _portraitColor * (pulse ? new Color(1f, 0.27f, 0.38f) : new Color(1f, 0.48f, 0.53f));
            portraitNoise.anchoredPosition = GlitchOffsets[(tick + 1) % GlitchOffsets.Length];
            foreach (var label in _messageLabels)
            {
                label.color = pulse ? new Color32(148, 27, 53, 255) : new Color32(95, 34, 49, 255);
                label.characterSpacing = pulse ? 2f : 0f;
            }
        }

        public void CorruptWarningText(int frame) => SetWarningText(BrokenWarningFrames[frame % BrokenWarningFrames.Length]);

        public void RestoreWarningText() => SetWarningText(_warningText);

        public void RevealArena()
        {
            corruption.SetActive(false);
            RestoreWarningText();
            scroll.gameObject.SetActive(false);

            // 오른쪽 상단 캐릭터 초상화는 끄지 않고 원형 그대로 전투 오브젝트/탄막/파티클 맨 앞에 보존합니다.
            if (portrait != null)
            {
                portrait.color = _portraitColor;
                if (portraitNoise != null)
                    portraitNoise.gameObject.SetActive(false);

                var portraitFrame = portrait.transform.parent;
                if (portraitFrame != null)
                {
                    portraitFrame.gameObject.SetActive(true);
                    portraitFrame.SetAsLastSibling();
                    var frameCanvas = portraitFrame.GetComponent<Canvas>();
                    if (frameCanvas == null)
                        frameCanvas = portraitFrame.gameObject.AddComponent<Canvas>();
                    frameCanvas.overrideSorting = true;
                    frameCanvas.sortingOrder = 25;

                    foreach (var graphic in portraitFrame.GetComponentsInChildren<Graphic>(true))
                        graphic.raycastTarget = false;
                }
            }
        }

        private void SetWarningText(string text)
        {
            warning.text = text;
            warningShadow.text = text;
        }

        private TMP_Text AddMessage(TokMessage prefab, string value)
        {
            var message = Instantiate(prefab, scroll.content);
            var label = message.transform.Find("BubbleLine/Bubble/MessageText").GetComponent<TMP_Text>();
            label.text = value;
            _messageLabels.Add(label);
            return label;
        }
    }
}
