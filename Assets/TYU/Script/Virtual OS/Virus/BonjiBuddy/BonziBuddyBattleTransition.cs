using System.Collections;
using SUNFISHH.Scripts.Sound;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace TYU.Script.Virtual_OS.Virus.BonjiBuddy
{
    public sealed class BonziBuddyBattleTransition : MonoBehaviour
    {
        [SerializeField] private Volume redVolume;
        [SerializeField] private EventChannelSO firstBattle;

        private float? _previousWeight;
        private bool _played;

        public void Play()
        {
            if (_played || !isActiveAndEnabled)
                return;

            _played = true;
            StartCoroutine(TintThenStartBattle());
        }

        private IEnumerator TintThenStartBattle()
        {
            _previousWeight = redVolume.weight;
            redVolume.weight = 1f;
            SoundManager.Play(SoundType.Fear);
            yield return new WaitForSecondsRealtime(0.8f);

            RestoreTint();
            yield return null;
            firstBattle.RaiseEvent(new FirstStageBattle());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            RestoreTint();
        }

        private void RestoreTint()
        {
            if (_previousWeight.HasValue && redVolume != null)
                redVolume.weight = _previousWeight.Value;

            _previousWeight = null;
        }

        public void ResetTransition()
        {
            StopAllCoroutines();
            _played = false;
            RestoreTint();
        }
    }
}
