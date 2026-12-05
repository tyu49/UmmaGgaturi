using System.Collections;
using UnityEngine;
using TYU.Script._LumenLib.CoreSystem.EventChannelSystem.Runtime;

namespace TYU.Script.Virtual_OS.Virus.Viruses
{
    public class VirusMEMEZ : AbstractVirus
    {
        [SerializeField] private MemezSequenceViews sequencePrefab;
        [SerializeField, Min(0f)] private float notepadSeconds = 4f;
        [SerializeField] private EventChannelSO firstBattle;

        private MemezSequenceViews _sequence;
        private Coroutine _cutscene;

        public bool IsPlaying => _cutscene != null;

        private void OnEnable() => IndividualEventBus<VirusEnum>.Subscribe(VirusEnum.MEMEZ, PlayBeforeBattle);

        private void OnDisable()
        {
            IndividualEventBus<VirusEnum>.UnSubscribe(VirusEnum.MEMEZ, PlayBeforeBattle);
            if (_cutscene != null)
                StopCoroutine(_cutscene);
            _cutscene = null;

            CloseSequence();
        }

        public override void KillHisComputer() => PlayBeforeBattle();

        [ContextMenu("Play Before Battle")]
        public void PlayBeforeBattle()
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || IsPlaying)
                return;

            if (sequencePrefab == null)
            {
                Debug.LogError("Assign the MEMZ sequence prefab.", this);
                return;
            }

            _sequence = Instantiate(sequencePrefab);
            _cutscene = StartCoroutine(PlayCutscene());
        }

        private IEnumerator PlayCutscene()
        {
            _sequence.Warning.Show();
            yield return new WaitUntil(() => _sequence.Warning.Choice != StillUsingComputer.Answer.Pending);

            if (_sequence.Warning.Choice == StillUsingComputer.Answer.No)
                EventBus<ChangeVirusDanger>.Publish(new ChangeVirusDanger(VirusEnum.MEMEZ, 80f));

            _sequence.Warning.Hide();
            _sequence.Notepad.Show();
            yield return new WaitForSecondsRealtime(notepadSeconds);
            yield return _sequence.Effects.Play();

            _sequence.Notepad.Hide();
            yield return _sequence.Detection.Play();

            CloseSequence();
            _cutscene = null;
            var ready = new MEMEZBattleReady();
            firstBattle?.RaiseEvent(ready);
            EventBus<MEMEZBattleReady>.Publish(ready);
        }

        private void CloseSequence()
        {
            if (_sequence == null)
                return;

            var sequence = _sequence;
            _sequence = null;
            sequence.gameObject.SetActive(false);
            Destroy(sequence.gameObject);
        }
    }

    public class MEMEZBattleReady : GameEvent
    {
    }
}
