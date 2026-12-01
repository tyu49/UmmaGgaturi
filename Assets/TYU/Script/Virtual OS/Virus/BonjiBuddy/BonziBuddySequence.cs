using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Virus.BonjiBuddy
{
    public class BonziBuddySequence : MonoBehaviour
    {
        [SerializeField] private BonziBuddy buddy;
        [SerializeField] private List<BuddyData> sequence = new List<BuddyData>();
        
        private int current = 0;

        private void Awake()
        {
            EventBus<NextBuddy>.Subscribe(GoNext);
        }

        private void OnDestroy()
        {
            EventBus<NextBuddy>.Unsubscribe(GoNext);
        }

        [ContextMenu("Test")]
        private void GoNext() => NextBuddy();
        private void GoNext(NextBuddy data) => NextBuddy();
        
        private void NextBuddy()
        {
            buddy.Change(sequence[current]);
            if (sequence[current].Auto)
                StartCoroutine(MakeDelay(sequence[current]));
            current++;
        }

        private IEnumerator MakeDelay(BuddyData data)
        {
            yield return new WaitForSeconds(data.Delay);
            NextBuddy();
        }
    }

    public class NextBuddy
    {
        
    }
    
}