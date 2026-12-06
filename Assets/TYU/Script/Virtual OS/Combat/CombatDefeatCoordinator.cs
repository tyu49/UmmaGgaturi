using System.Collections;
using System.Collections.Generic;
using SUNFISHH.Scripts.System;
using UnityEngine;

namespace TYU.Script.Virtual_OS.Combat
{
    /// <summary>
    /// 모든 스테이지의 전투 패배(CombatEndEvent.IsClear == false)를 단일 진입점으로 처리하는 오케스트레이터입니다.
    /// 등록된 IStageDefeatHandler를 다형성으로 호출해 3초 암전 후 전투 전 일반 배경화면으로 복귀시킵니다.
    /// </summary>
    public sealed class CombatDefeatCoordinator : MonoBehaviour
    {
        private static readonly List<IStageDefeatHandler> Handlers = new();
        private static CombatDefeatCoordinator _instance;

        [SerializeField, Min(0f)] private float blackoutSeconds = 3f;

        private IScreenTransition _transition;
        private Coroutine _routine;
        private bool _isHandlingDefeat;

        public bool IsHandlingDefeat => _isHandlingDefeat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Handlers.Clear();
            _instance = null;
        }

        public static void Register(IStageDefeatHandler handler)
        {
            if (handler == null)
                return;

            if (!Handlers.Contains(handler))
                Handlers.Add(handler);
        }

        public static void Unregister(IStageDefeatHandler handler)
        {
            if (handler == null)
                return;

            Handlers.Remove(handler);
        }

        public static CombatDefeatCoordinator EnsureInstance()
        {
            if (_instance != null)
                return _instance;

            _instance = FindAnyObjectByType<CombatDefeatCoordinator>();
            return _instance;
        }

        public void SetTransition(IScreenTransition transition)
        {
            if (transition != null)
                _transition = transition;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                // Destroy()는 프레임 끝에 실행되므로 중복 인스턴스의 OnEnable 구독을 즉시 차단합니다.
                enabled = false;
                Destroy(gameObject);
                return;
            }

            _instance = this;
            _transition ??= new InstantBlackoutTransition();
        }

        private void OnEnable()
        {
            if (_instance != null && _instance != this)
                return;

            EventBus<CombatEndEvent>.Subscribe(OnCombatEnded);
        }

        private void OnDisable()
        {
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            _isHandlingDefeat = false;
        }

        private void OnDestroy()
        {
            EventBus<CombatEndEvent>.Unsubscribe(OnCombatEnded);
            if (_instance == this)
                _instance = null;
        }

        private void OnCombatEnded(CombatEndEvent result)
        {
            if (this == null || !isActiveAndEnabled || result.IsClear || _isHandlingDefeat)
                return;

            var handler = FindHandler(result.Stage);
            if (handler == null)
                return;

            _isHandlingDefeat = true;
            _routine = StartCoroutine(HandleDefeatRoutine(handler));
        }

        private static IStageDefeatHandler FindHandler(int stage)
        {
            for (int i = Handlers.Count - 1; i >= 0; i--)
            {
                var h = Handlers[i];
                if (h is Object unityObj && unityObj == null)
                {
                    Handlers.RemoveAt(i);
                    continue;
                }

                if (h.StageNumber == stage && h.CanHandleDefeat)
                    return h;
            }

            return null;
        }

        private IEnumerator HandleDefeatRoutine(IStageDefeatHandler handler)
        {
            handler.OnDefeatStarted();
            _transition ??= new InstantBlackoutTransition();

            try
            {
                yield return _transition.Execute(blackoutSeconds, handler.RestorePreBattleState);
            }
            finally
            {
                _isHandlingDefeat = false;
                _routine = null;
            }

            EventBus<CombatDefeatRecoveredEvent>.Publish(new CombatDefeatRecoveredEvent(handler.StageNumber));
        }
    }
}
