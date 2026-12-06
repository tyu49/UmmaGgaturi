using Latte_Lover.LHS_PackageImport._03._Scripts;
using SUNFISHH.Scripts.Feedback;
using UnityEngine;

namespace TYU.Script.Virtual_OS.GgaturiTok.Stage4
{
    /// <summary>
    /// 프로젝트 표준 UIEffectCamera / EffectPoolManager를 통해 Stage 4 전용 파티클을 안전하게 재생·해제합니다.
    /// </summary>
    internal static class ILoveYouFxPlayer
    {
        public static EffectPlayer Play(
            EffectPlayer prefab,
            Vector2 uiPos,
            float angle = 0f,
            float scale = 1f,
            Transform follow = null,
            Vector2 offset = default,
            float life = 0f,
            Object owner = null)
        {
            if (prefab == null || !UIEffectCamera.CanPlay)
                return null;

            return UIEffectCamera.Play(prefab, uiPos, angle, scale, follow, offset, life, owner);
        }

        public static void Release(EffectPlayer fx, Object owner)
        {
            if (fx == null)
                return;

            FxTracker.Release(fx, owner);
        }

        /// <summary>
        /// 잔여 파티클을 남기지 않고 즉시 정지·소거(StopEmittingAndClear + 비활성화)한 뒤 풀에 반환합니다.
        /// </summary>
        public static void ReleaseImmediate(EffectPlayer fx, Object owner)
        {
            if (fx == null)
                return;

            if (FxTracker.IsOwnedBy(fx, owner))
            {
                fx.ResetEffect();
                FxTracker.Release(fx, owner);
                return;
            }

            if (fx.gameObject.activeSelf && owner == null)
                fx.ResetEffect();
        }

        public static void SetAngle(EffectPlayer fx, Object owner, float angle)
        {
            if (!FxTracker.IsOwnedBy(fx, owner))
                return;

            fx.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
