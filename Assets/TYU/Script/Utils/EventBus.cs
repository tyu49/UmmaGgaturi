using System;
using System.Collections.Generic;
using UnityEngine;

namespace TYU.Script
{
    /// <summary>
    /// Disable Domain Reload 환경에서 Play Mode 재시작 시 모든 제네릭 EventBus&lt;T&gt; 구독자를 초기화합니다.
    /// </summary>
    internal static class EventBusRegistry
    {
        private static readonly List<Action> ResetActions = new();

        public static void RegisterReset(Action resetAction)
        {
            if (resetAction != null)
                ResetActions.Add(resetAction);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            for (int i = 0; i < ResetActions.Count; i++)
                ResetActions[i]?.Invoke();
        }
    }

    public static class EventBus<T>
    {
        public static event Action<T> OnEvent;

        static EventBus()
        {
            EventBusRegistry.RegisterReset(Clear);
        }

        public static void Clear() => OnEvent = null;

        public static void Publish(T data)
        {
            var snapshot = OnEvent;
            if (snapshot == null)
                return;

            var list = snapshot.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] is not Action<T> handler)
                    continue;

                // 파괴된 UnityEngine.Object 구독자는 자동 정리해 MissingReferenceException 전파를 막습니다.
                if (handler.Target is UnityEngine.Object unityObj && unityObj == null)
                {
                    OnEvent -= handler;
                    continue;
                }

                try
                {
                    handler.Invoke(data);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        public static void Subscribe(Action<T> action)
        {
            OnEvent += action;
        }

        public static void Unsubscribe(Action<T> action)
        {
            OnEvent -= action;
        }
    }
}
