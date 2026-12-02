using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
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

        public void Change(BuddyData data)
        {
            tweenAnimation.animation.Trigger();
            txt.ChangeState(data);
            img.sprite = data.Image;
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
    }
}