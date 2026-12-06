using System;
using System.Collections.Generic;
using PrimeTween;
using SUNFISHH.Scripts;
using SUNFISHH.Scripts.Sound;
using SUNFISHH.Scripts.System;
using TYU.Script.Virtual_OS.GgaturiTok;
using UnityEngine;
using UnityEngine.SubsystemsImplementation;
using UnityEngine.UI;

namespace TYU.Script.Virtual_OS.Virus.BonjiBuddy
{
    public class BonziBuddy : MonoBehaviour
    {
        [SerializeField] private TweenAnimationComponent tweenAnimation;
        [SerializeField] private Image img;
        [SerializeField] private TextBubble txt;
        [SerializeField]private List<BuddyData> myData = new List<BuddyData>();
        [SerializeField] private int Value;
        [SerializeField] private GameObject bonzi;
        public void Change(BuddyData data)
        {
            tweenAnimation.animation.Trigger();
            txt.ChangeState(data);
            img.sprite = data.Image;
            if (data.HasText) SoundManager.Play(SoundType.ChatReceive);
            if(data.MakeNewWindow)
                EventBus<MakeNewWindow>.Publish(new MakeNewWindow(data.Window));
        }

        private void Awake()
        {
            EventBus<CombatEndEvent>.Subscribe(DisableBonzi);
        }

        private void DisableBonzi(CombatEndEvent dd)
        {
            GameObject target = bonzi != null ? bonzi : ResolveFallbackTarget();
            if (target != null && target.activeSelf)
                target.SetActive(false);
        }

        private GameObject ResolveFallbackTarget()
        {
            var rootCanvas = GetComponentInParent<Canvas>(true);
            return rootCanvas != null ? rootCanvas.gameObject : gameObject;
        }

        private void OnDestroy()
        {
            EventBus<CombatEndEvent>.Unsubscribe(DisableBonzi);
        }
    }

    [System.Serializable]
    public struct BuddyData
    {
        [field: SerializeField] public Sprite Image { get; private set; }
        [field: SerializeField] public bool HasText { get; private set; }
        [field: SerializeField, TextArea(2, 30)] public string Text { get; private set; }
        [field: SerializeField] public bool Auto { get; private set; }
        [field: SerializeField] public float Delay { get; private set; }
        [field:SerializeField] public bool MakeNewWindow { get; private set; }
        [field: SerializeField] public AbstractWindow Window { get; private set; }
    }
}