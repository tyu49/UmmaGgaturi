using System.Collections;
using SUNFISHH.Scripts.System;
using TMPro;
using TYU.Script;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;

namespace SUNFISHH.Scripts.Stage
{
    public class SecondStageBattle : GameEvent
    {
    }
    
    public class StageTwoBridge : MonoBehaviour
    {
        [SerializeField] private EventChannelSO channel; 
        [SerializeField] private StageFlow flow;
        [SerializeField] private int stage = 2;

        [Header("Infection")]
        [SerializeField] private CanvasGroup redScreen;
        [SerializeField] private TMP_Text message;
        [SerializeField] private string messageText = "죽을 시간이다!!";
        [SerializeField] private float fadeInTime = 0.2f;
        [SerializeField] private float holdTime = 1.6f;
        [SerializeField] private float fadeOutTime = 0.6f;

        [Header("Test")]
        [SerializeField] private bool startOnPlay;

        private bool _started;

        private void Awake()
        {
            if (flow == null) flow = FindAnyObjectByType<StageFlow>();
            SetRed(0f);
        }

        private void OnEnable()
        {
            if (channel != null)
            {
                channel.AddListener<FirstStageBattle>(HandleTransition); 
                channel.AddListener<SecondStageBattle>(HandleBattle);
            }
            EventBus<CombatEndEvent>.Subscribe(HandleCombatEnd);
        }

        private void OnDisable()
        {
            if (channel != null)
            {
                channel.RemoveListener<FirstStageBattle>(HandleTransition);
                channel.RemoveListener<SecondStageBattle>(HandleBattle);
            }
            EventBus<CombatEndEvent>.Unsubscribe(HandleCombatEnd);
        }

        private void Start()
        {
            if (startOnPlay) Play();
        }

        private void HandleTransition(FirstStageBattle e) => Play();

        private void HandleBattle(SecondStageBattle e) => Play();

        [ContextMenu("Play")]
        public void Play()
        {
            if (_started || flow == null) return;
            _started = true;
            StartCoroutine(InfectRoutine());
        }

        private IEnumerator InfectRoutine()
        {
            if (message != null) message.text = messageText;
            yield return Fade(0f, 1f, fadeInTime);
            yield return new WaitForSeconds(holdTime);
            yield return Fade(1f, 0f, fadeOutTime);

            flow.StartBattle();
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                SetRed(Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            SetRed(to);
        }

        private void SetRed(float alpha)
        {
            if (redScreen == null) return;
            redScreen.alpha = alpha;
            redScreen.blocksRaycasts = alpha > 0f;
        }

        private void HandleCombatEnd(CombatEndEvent e)
        {
            if (e.Stage != stage) return;

            StopAllCoroutines();
            SetRed(0f);
            if (e.IsClear) EventBus<CloudNoticeEvent>.Publish(new CloudNoticeEvent(stage));
        }
    }
}
