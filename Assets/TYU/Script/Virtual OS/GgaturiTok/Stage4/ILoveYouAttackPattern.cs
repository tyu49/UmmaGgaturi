using System;
using System.Collections;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    public abstract class ILoveYouAttackPattern : MonoBehaviour
    {
        public event Action<ILoveYouAttackPattern> Started;
        public event Action<ILoveYouAttackPattern, bool> Ended;

        private Coroutine _execution;
        private bool _running;
        private ILoveYouPatternEffects _effects;

        internal bool TryStart(Boss_ILOVEYOU boss)
        {
            if (!isActiveAndEnabled || _running)
                return false;

            _running = true;
            Started?.Invoke(this);
            if (_running)
                _execution = StartCoroutine(Execute(boss));

            return true;
        }

        private IEnumerator Execute(Boss_ILOVEYOU boss)
        {
            yield return Run(boss);
            Finish(completed: true);
        }

        protected abstract IEnumerator Run(Boss_ILOVEYOU boss);

        private protected ILoveYouPatternEffects CreateEffects(Boss_ILOVEYOU boss) =>
            _effects = new ILoveYouPatternEffects(boss, GetType().Name);

        protected virtual void OnCancelled() { }

        internal void Cancel()
        {
            if (!_running)
                return;

            if (_execution != null)
                StopCoroutine(_execution);

            Finish(completed: false);
        }

        private void Finish(bool completed)
        {
            if (!_running)
                return;

            _execution = null;
            _running = false;
            _effects?.Clear();
            _effects = null;
            if (!completed)
                OnCancelled();

            Ended?.Invoke(this, completed);
        }

        protected virtual void OnDisable() => Cancel();
    }
}
