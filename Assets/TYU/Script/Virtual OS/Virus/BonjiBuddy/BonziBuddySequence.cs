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
        [SerializeField] private GameObject presentationRoot;
        [SerializeField] private BonziBuddyBattleTransition battleTransition;
        
        private int current = 0;
        private bool _started;

        private void Awake()
        {
            EventBus<NextBuddy>.Subscribe(GoNext);
        }

        private void OnDestroy()
        {
            EventBus<NextBuddy>.Unsubscribe(GoNext);
        }

        [ContextMenu("Test")]
        public void PlaySequence()
        {
            if (!UnityEngine.Application.isPlaying || _started || sequence.Count == 0)
                return;

            _started = true;
            presentationRoot.SetActive(true);
            NextBuddy();
        }

        private void GoNext(NextBuddy data) => NextBuddy();
        
        private void NextBuddy()
        {
            if (!_started || current >= sequence.Count)
                return;

            var data = sequence[current++];
            buddy.Change(data);
            if (data.Auto)
                StartCoroutine(MakeDelay(data));
            else if (current == sequence.Count)
                battleTransition.Play();
        }

        private IEnumerator MakeDelay(BuddyData data)
        {
            yield return new WaitForSeconds(data.Delay);
            if (current == sequence.Count)
                battleTransition.Play();
            else
                NextBuddy();
        }

        public void ResetToPreSequence()
        {
            StopAllCoroutines();
            _started = false;
            current = 0;
            if (presentationRoot != null)
                presentationRoot.SetActive(false);
        }
    }

    public class NextBuddy
    {
        
    }
    
}
